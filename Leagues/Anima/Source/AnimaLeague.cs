using GameServer.Core;
using GameServer.Core.Protocol.Instance;

/// <summary>
/// Anima league entry point (LeagueRank 0).
/// Compiled standalone by LocalExile's ModHost with ONLY GameServer.Modding, GameServer.Core, and
/// GameServer.Gateway (no Modules/Core/Game reference and no implicit static Program/Game usings).
/// Runs strictly before Core modules (ModuleRank 1), intercepting LECE-appended <c>anima_*</c> Harvest
/// 3.13 crafts on <c>C→S 0x274</c> while passing kept 3.29 crafts through to <c>HarvestModule</c>.
/// </summary>
public sealed class AnimaLeague : League
{
    const byte HarvestSlot = PlayerInventories.HarvestCrafting; // row 43
    const string HarvestWindow = "harvest";

    // LifeforceType integers verified from 3.29.3c HarvestCraftOptions.sql.
    const string WildId = "Metadata/Items/Currency/HarvestSeedRed";
    const string VividId = "Metadata/Items/Currency/HarvestSeedGreen";
    const string PrimalId = "Metadata/Items/Currency/HarvestSeedBlue";
    const string SacredId = "Metadata/Items/Currency/HarvestSeedBoss";
    const string RancourId = "Metadata/Items/Currency/HarvestSeedFaridun";

    sealed record AnimaHarvestRow(
        ushort Hash,
        string Id,
        string Command,
        string Parameter,
        int LifeforceType,
        int LifeforceCost,
        int SacredCost,
        int RancourCost);

    sealed record Paid(PlayerInventories.Payment? Inventory, AccountStash.Payment? Stash);
    sealed record CraftOutcome(uint RemovedId, InventoryItem Changed, List<Paid> Payments);

    public override LeagueRules? Rules => new()
    {
        AscendancyChoiceInHideout = true,
    };

    Dictionary<ushort, AnimaHarvestRow>? _animaCrafts;
    int? _luminaryRow;

    const string MenagerieDisabledMessage =
        "The Menagerie is disabled in Anima League. Capture red beasts in maps to drop itemized Beast Crafting Orbs.";

    public override void Load(IModuleContext league)
    {
        _animaCrafts = LoadAnimaHarvestRows();
        _luminaryRow = FindAscendancyRow("Luminary");
        league.Log($"[anima-league] LeagueRank 0 loaded ({_animaCrafts.Count} anima_* HarvestCraftOptions rows indexed, Luminary row={_luminaryRow?.ToString() ?? "not found"})");

        // Block Menagerie travel at LeagueRank 0 (strictly before BestiaryModule) so it refuses on click without traveling.
        GameEvents.Packet(InstanceWaypoints.VisitMenagerieId).Add(league.Manifest.Id, async (player, _) =>
        {
            await Program.Send(player,
                InstanceChat.ChatLine(MenagerieDisabledMessage),
                "Anima block Menagerie pin");
            league.Log($"[anima-league] blocked 0x017b Menagerie travel for {player.Character.Name}");
            return true;
        });

        GameEvents.Packet(InstanceItems.CommandId).Add(league.Manifest.Id, async (player, bytes) =>
        {
            if (InstanceItems.ReadCommand(bytes).Id != InstanceItems.WarpToMenagerieCommand)
                return false;
            await Program.Send(player,
                InstanceChat.ChatLine(MenagerieDisabledMessage),
                "Anima block /menagerie");
            league.Log($"[anima-league] blocked /menagerie command for {player.Character.Name}");
            return true;
        });

        GameEvents.Packet(InstanceWaypoints.AscendancyChosenId).Add(league.Manifest.Id, async (player, bytes) =>
        {
            if (bytes.Length < InstanceWaypoints.AscendancyChosenLength)
                return false;
            int? luminaryRow = _luminaryRow ??= FindAscendancyRow("Luminary");
            if (luminaryRow is int row && bytes[2] == row)
            {
                await Program.Send(player,
                    InstanceChat.ChatLine("[Anima] Luminary is disabled in Anima League because Mercenaries are disabled."),
                    "Anima block Luminary ascendancy");
                league.Log($"[anima-league] blocked Luminary (row {row}) selection for {player.Character.Name}");
                return true;
            }
            return false;
        });

        GameEvents.Packet(InstanceHarvest.CraftId).Add(league.Manifest.Id, async (player, bytes) =>
        {
            if (player.ModuleWindow != HarvestWindow)
                return false;

            ushort hash;
            try { hash = InstanceHarvest.ReadCraft(bytes); }
            catch (Exception) { return false; }

            var rows = _animaCrafts ??= LoadAnimaHarvestRows();
            if (!rows.TryGetValue(hash, out var row))
                return false; // Kept 3.29 craft: pass through to HarvestModule (ModuleRank 1).

            await HandleAnimaCraftAsync(league, player, row);
            return true;
        });
    }

    static int? FindAscendancyRow(string ascendancyId)
    {
        var table = ClientTables.TableOrNull("Ascendancy");
        if (table is null) return null;
        for (int i = 0; i < table.Count; i++)
        {
            if (table.Row(i) is { } row && string.Equals(row.Text("Id"), ascendancyId, StringComparison.OrdinalIgnoreCase))
                return i;
        }
        return null;
    }

    static Dictionary<ushort, AnimaHarvestRow> LoadAnimaHarvestRows()
    {
        var map = new Dictionary<ushort, AnimaHarvestRow>();
        var table = ClientTables.TableOrNull("HarvestCraftOptions");
        if (table is null) return map;

        for (int i = 0; i < table.Count; i++)
        {
            if (table.Row(i) is not { } row) continue;
            string cmd = row.Text("Command") ?? "";
            if (!cmd.StartsWith("anima_", StringComparison.OrdinalIgnoreCase)) continue;
            ushort hash = (ushort)row.Int("HASH16");
            if (hash == 0) continue;
            map[hash] = new AnimaHarvestRow(
                hash,
                row.Text("Id") ?? $"0x{hash:x4}",
                cmd,
                row.Text("Parameters") ?? "",
                row.Int("LifeforceType"),
                row.Int("LifeforceCost"),
                row.Int("SacredCost"),
                row.Int("RancourCost"));
        }
        return map;
    }

    static async Task HandleAnimaCraftAsync(IModuleContext league, Player player, AnimaHarvestRow row)
    {
        var catalog = Program.Items;
        string charName = string.IsNullOrEmpty(player.Character.Name) ? "Exile" : player.Character.Name;
        var items = PlayerInventories.For(charName, catalog);
        var stash = AccountStash.For(
            AccountStash.Key(player.Character.Account ?? charName, player.Character.League),
            catalog);

        var costs = new List<(uint Hash, int Amount)>(3);
        string? primaryId = row.LifeforceType switch
        {
            1 => WildId,
            2 => VividId,
            3 => PrimalId,
            _ => null,
        };
        if (primaryId is not null && row.LifeforceCost > 0 && catalog.ById(primaryId) is { } primary)
            costs.Add((primary.Hash, row.LifeforceCost));
        if (row.SacredCost > 0 && catalog.ById(SacredId) is { } sacred)
            costs.Add((sacred.Hash, row.SacredCost));
        if (row.RancourCost > 0 && catalog.ById(RancourId) is { } rancour)
            costs.Add((rancour.Hash, row.RancourCost));

        string? refusal = null;
        var outcome = Saves.Atomically<CraftOutcome?>(() =>
        {
            var targets = items.Items(HarvestSlot);
            if (targets.Count != 1)
            {
                refusal = "Place exactly one item in the Horticrafting Station slot.";
                return null;
            }
            foreach (var (hash, amt) in costs)
            {
                if ((long)items.Count(PlayerInventories.MainInventory, hash) + stash.CountOf(hash) < amt)
                {
                    refusal = "Insufficient Lifeforce / Sacred / Rancour.";
                    return null;
                }
            }
            var crafted = ApplyCraft(row, targets[0].Item, catalog, Random.Shared, out refusal);
            if (crafted is null) return null;

            var payments = new List<Paid>(costs.Count);
            foreach (var (hash, amt) in costs)
            {
                int inInv = items.Count(PlayerInventories.MainInventory, hash);
                int fromInv = Math.Min(amt, inInv);
                var paidInv = fromInv > 0 ? items.Pay(PlayerInventories.MainInventory, hash, fromInv) : null;
                var paidStash = amt > fromInv ? stash.Pay(hash, amt - fromInv) : null;
                payments.Add(new Paid(paidInv, paidStash));
            }
            var changed = items.Change(HarvestSlot, targets[0].Id, _ => crafted);
            if (changed is null)
            {
                refusal = "Item disappeared during craft.";
                return null;
            }
            return new CraftOutcome(targets[0].Id, changed, payments);
        });

        await Program.Send(player, InstanceHarvest.CraftResult(0), $"0x0276 Anima Harvest {row.Id}");
        if (outcome is null)
        {
            if (refusal is not null)
                await Program.Send(player, InstanceChat.ChatLine($"[Anima Harvest] {refusal}"), "Anima Harvest refusal");
            return;
        }

        await Program.Send(player, InstanceItems.InventoryChange(
            PlayerInventories.InventoryId(HarvestSlot),
            items.NextRevision(HarvestSlot),
            [outcome.RemovedId],
            [outcome.Changed]),
            $"Anima Harvest {row.Id}: updated slot 43");

        foreach (var payment in outcome.Payments)
        {
            if (payment.Inventory is { } paid)
                await Program.Send(player, InstanceItems.InventoryChange(
                    PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                    items.NextRevision(PlayerInventories.MainInventory),
                    [.. paid.Removed, .. paid.Changed.Select(c => c.Id)],
                    paid.Changed),
                    $"Anima Harvest {row.Id}: Lifeforce paid");

            if (payment.Stash is { } stashPaid)
            {
                foreach (var (tab, (removed, changed)) in stashPaid.Tabs)
                {
                    if (player.Connection.StashTabsSent.Contains(tab))
                        await Program.Send(player, InstanceItems.InventoryChange(
                            stash.InventoryOf(tab),
                            stash.NextRevision(tab),
                            [.. removed, .. changed.Select(c => c.Id)],
                            changed,
                            stash.IsGuild ? InstanceStash.GuildManager : (byte)0),
                            $"Anima Harvest {row.Id}: stash tab {tab} paid");
                }
            }
        }

        league.Log($"[anima-league] {player.Character.Name} ran 3.13 craft {row.Id}");
    }

    static Item? ApplyCraft(AnimaHarvestRow row, Item item, ItemCatalog catalog, Random rng, out string? refusal)
    {
        refusal = null;
        if (item.Corrupted || item.Mirrored || item.Split)
        {
            refusal = "Cannot craft corrupted, mirrored, or split items.";
            return null;
        }
        var baseType = catalog.ByHash(item.TypeHash);
        if (baseType is null) { refusal = "Unknown base type."; return null; }

        var explicits = item.Mods.Where(m => m.Section == ModSection.Explicit).ToList();
        var nonExplicits = item.Mods.Where(m => m.Section != ModSection.Explicit).ToList();
        int fracturedCount = Math.Min(item.FracturedCount, explicits.Count);

        bool HasMod(string needle) =>
            explicits.Any(m => catalog.Mods.ByHash(m.Hash)?.Id.Contains(needle, StringComparison.OrdinalIgnoreCase) == true);

        bool keepPrefixes = HasMod("PrefixesCannotBeChanged");
        bool keepSuffixes = HasMod("SuffixesCannotBeChanged");
        bool noAttack = HasMod("CannotRollAttack");
        bool noCaster = HasMod("CannotRollCaster");

        bool IsProtected(int index)
        {
            if (index < fracturedCount) return true;
            var def = catalog.Mods.ByHash(explicits[index].Hash);
            if (def is null) return true;
            return (keepPrefixes && def.GenerationType == 1) || (keepSuffixes && def.GenerationType == 2);
        }

        int PrefixCount() => explicits.Count(m => catalog.Mods.ByHash(m.Hash)?.GenerationType == 1);
        int SuffixCount() => explicits.Count(m => catalog.Mods.ByHash(m.Hash)?.GenerationType == 2);
        bool MatchesTag(ModCatalog.Mod d, string tag) =>
            string.IsNullOrEmpty(tag)
            || (tag.Equals("influence", StringComparison.OrdinalIgnoreCase)
                ? d.Id.Contains("Influence", StringComparison.OrdinalIgnoreCase)
                : d.Tags.Contains(tag));

        ModCatalog.Mod? Pick(string tag, int? forceGen, HashSet<ushort> used)
        {
            int domain = baseType.Class.Contains("Flask", StringComparison.OrdinalIgnoreCase) ? 2
                : baseType.Class.Contains("Jewel", StringComparison.OrdinalIgnoreCase) ? 21 : 1;
            var pool = catalog.Mods.All.Where(m =>
                m.Domain == domain
                && (m.GenerationType == 1 || m.GenerationType == 2)
                && (forceGen is null || m.GenerationType == forceGen.Value)
                && m.Level <= Math.Max(1, (int)item.ItemLevel)
                && !used.Contains(m.Hash)
                && (!noAttack || !m.Tags.Contains("attack"))
                && (!noCaster || !m.Tags.Contains("caster"))
                && MatchesTag(m, tag)
                && !(tag == "influence" && item.Influences == ItemInfluence.None)
                && (m.GenerationType == 1 ? PrefixCount() < 3 : SuffixCount() < 3))
                .ToList();
            return pool.Count == 0 ? null : pool[rng.Next(pool.Count)];
        }

        switch (row.Command.ToLowerInvariant())
        {
            case "anima_augment":
            {
                if (item.Rarity != ItemRarity.Rare) { refusal = "Requires a Rare item."; return null; }
                var next = Pick(row.Parameter, null, explicits.Select(m => m.Hash).ToHashSet());
                if (next is null) { refusal = $"No open affix slot or eligible '{row.Parameter}' modifier."; return null; }
                explicits.Add(next.Roll(ModSection.Explicit, rng));
                return item with { Mods = [.. nonExplicits, .. explicits] };
            }
            case "anima_remove":
            {
                var pool = Enumerable.Range(0, explicits.Count)
                    .Where(i => !IsProtected(i) && catalog.Mods.ByHash(explicits[i].Hash) is { } d && MatchesTag(d, row.Parameter))
                    .ToList();
                if (pool.Count == 0) { refusal = $"No removable '{row.Parameter}' modifier."; return null; }
                explicits.RemoveAt(pool[rng.Next(pool.Count)]);
                return item with { Mods = [.. nonExplicits, .. explicits] };
            }
            case "anima_rem_non_add":
            {
                if (item.Rarity != ItemRarity.Rare) { refusal = "Requires a Rare item."; return null; }
                var pool = Enumerable.Range(0, explicits.Count)
                    .Where(i => !IsProtected(i) && catalog.Mods.ByHash(explicits[i].Hash) is { } d && !MatchesTag(d, row.Parameter))
                    .ToList();
                if (pool.Count == 0) { refusal = $"No removable non-'{row.Parameter}' modifier."; return null; }
                explicits.RemoveAt(pool[rng.Next(pool.Count)]);
                var next = Pick(row.Parameter, null, explicits.Select(m => m.Hash).ToHashSet());
                if (next is null) { refusal = $"No eligible '{row.Parameter}' modifier."; return null; }
                explicits.Add(next.Roll(ModSection.Explicit, rng));
                return item with { Mods = [.. nonExplicits, .. explicits] };
            }
            case "anima_keep_prefixes":
            case "anima_keep_suffixes":
            {
                if (item.Rarity != ItemRarity.Rare) { refusal = "Requires a Rare item."; return null; }
                int keepGen = row.Command.Equals("anima_keep_prefixes", StringComparison.OrdinalIgnoreCase) ? 1 : 2;
                int rollGen = keepGen == 1 ? 2 : 1;
                explicits = explicits.Where((m, i) => i < fracturedCount || catalog.Mods.ByHash(m.Hash)?.GenerationType == keepGen).ToList();
                var used = explicits.Select(m => m.Hash).ToHashSet();
                int count = rng.Next(1, 4);
                for (int i = 0; i < count; i++)
                {
                    var next = Pick("", rollGen, used);
                    if (next is null) break;
                    used.Add(next.Hash);
                    explicits.Add(next.Roll(ModSection.Explicit, rng));
                }
                return item with { Mods = [.. nonExplicits, .. explicits] };
            }
            case "anima_more_likely":
            case "anima_much_more_likely":
            {
                if (item.Rarity != ItemRarity.Rare) { refusal = "Requires a Rare item."; return null; }
                bool much = row.Command.Equals("anima_much_more_likely", StringComparison.OrdinalIgnoreCase);
                var tags = explicits.SelectMany(m => catalog.Mods.ByHash(m.Hash)?.Tags ?? (IEnumerable<string>)Array.Empty<string>()).ToHashSet(StringComparer.OrdinalIgnoreCase);
                explicits = explicits.Where((_, i) => IsProtected(i)).ToList();
                var used = explicits.Select(m => m.Hash).ToHashSet();
                for (int i = 0; i < (much ? 5 : 4); i++)
                {
                    string t = tags.Count > 0 && rng.Next(100) < (much ? 80 : 55) ? tags.ElementAt(rng.Next(tags.Count)) : "";
                    var next = Pick(t, null, used) ?? Pick("", null, used);
                    if (next is null) break;
                    used.Add(next.Hash);
                    explicits.Add(next.Roll(ModSection.Explicit, rng));
                }
                return item with { Mods = [.. nonExplicits, .. explicits] };
            }
            case "anima_fracture_prefix":
            case "anima_fracture_suffix":
            case "anima_fracture_random":
            {
                if (item.FracturedCount > 0 || item.Influences != ItemInfluence.None || item.Synthesised)
                {
                    refusal = "Cannot fracture fractured, influenced, or synthesised items.";
                    return null;
                }
                List<int> pool;
                if (row.Command.Equals("anima_fracture_prefix", StringComparison.OrdinalIgnoreCase))
                {
                    pool = Enumerable.Range(0, explicits.Count).Where(i => catalog.Mods.ByHash(explicits[i].Hash)?.GenerationType == 1).ToList();
                    if (pool.Count < 3) { refusal = "Requires at least 3 Prefixes."; return null; }
                }
                else if (row.Command.Equals("anima_fracture_suffix", StringComparison.OrdinalIgnoreCase))
                {
                    pool = Enumerable.Range(0, explicits.Count).Where(i => catalog.Mods.ByHash(explicits[i].Hash)?.GenerationType == 2).ToList();
                    if (pool.Count < 3) { refusal = "Requires at least 3 Suffixes."; return null; }
                }
                else
                {
                    if (explicits.Count < 5) { refusal = "Requires at least 5 modifiers."; return null; }
                    pool = Enumerable.Range(0, explicits.Count).ToList();
                }
                int pick = pool[rng.Next(pool.Count)];
                var chosen = explicits[pick];
                explicits.RemoveAt(pick);
                explicits.Insert(0, chosen);
                return item with { Mods = [.. nonExplicits, .. explicits], FracturedCount = 1 };
            }
            case "anima_synthesise":
            {
                if (item.Influences != ItemInfluence.None || item.FracturedCount > 0 || item.Synthesised)
                {
                    refusal = "Cannot synthesise influenced, fractured, or synthesised items.";
                    return null;
                }
                var pool = catalog.Mods.All
                    .Where(m => m.Id.Contains("SynthesisImplicit", StringComparison.OrdinalIgnoreCase) && m.Domain == 1)
                    .ToList();
                if (pool.Count == 0) { refusal = "No Synthesis implicits in catalog."; return null; }
                int count = rng.Next(100) < 10 ? 3 : rng.Next(100) < 30 ? 2 : 1;
                var nonImps = item.Mods.Where(m => m.Section != ModSection.Implicit).ToList();
                var imps = new List<ItemMod>(count);
                var used = new HashSet<ushort>();
                for (int i = 0; i < count; i++)
                {
                    var sm = pool[rng.Next(pool.Count)];
                    if (used.Add(sm.Hash)) imps.Add(sm.Roll(ModSection.Implicit, rng));
                }
                return item with { Mods = [.. imps, .. nonImps], Synthesised = true };
            }
            case "anima_lucky_prefixes":
            case "anima_lucky_suffixes":
            {
                int targetGen = row.Command.Equals("anima_lucky_prefixes", StringComparison.OrdinalIgnoreCase) ? 1 : 2;
                bool touched = false;
                for (int i = 0; i < explicits.Count; i++)
                {
                    var def = catalog.Mods.ByHash(explicits[i].Hash);
                    if (def is null || def.GenerationType != targetGen) continue;
                    var a = def.Roll(ModSection.Explicit, rng).Values;
                    var b = def.Roll(ModSection.Explicit, rng).Values;
                    var best = new int[a.Count];
                    for (int k = 0; k < a.Count; k++)
                        best[k] = Math.Abs(a[k]) >= Math.Abs(b[k]) ? a[k] : b[k];
                    explicits[i] = explicits[i] with { Values = best };
                    touched = true;
                }
                if (!touched) { refusal = $"No {(targetGen == 1 ? "Prefix" : "Suffix")} modifiers."; return null; }
                return item with { Mods = [.. nonExplicits, .. explicits] };
            }
            default:
                refusal = $"Unknown Anima Harvest command '{row.Command}'.";
                return null;
        }
    }
}
