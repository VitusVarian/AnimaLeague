using GameServer.Core;
using GameServer.Core.Protocol.Instance;

/// <summary>
/// Classic 3.13 Harvest recipes running inside the native Horticrafting Station using modern Lifeforce
/// (Wild/Vivid/Primal + Sacred Lifeforce + Crystallised Rancour).
/// <para>
/// Supported 3.13 crafts (works on influenced items, mirroring classic 3.13):
///   - Augment &lt;tag&gt;
///   - Remove &lt;tag&gt;
///   - Remove non-&lt;tag&gt;, Add &lt;tag&gt;
///   - Reforge keeping Prefixes / keeping Suffixes
///   - Reforge more likely / much more likely
///   - Fracture 1/3 Prefix / 1/3 Suffix / 1/5 Random
///   - Synthesise item
///   - Reroll Prefix / Suffix values (Lucky Divine)
/// Non-contradictory 3.29 utility crafts remain active in the native station.
/// </para>
/// </summary>
public static class Harvest313
{
    public const byte HarvestSlot = PlayerInventories.HarvestCrafting; // row 43

    // Exact verified 3.29.3c BaseItemTypes IDs.
    public const string WildLifeforceId = "Metadata/Items/Currency/HarvestSeedRed";
    public const string VividLifeforceId = "Metadata/Items/Currency/HarvestSeedGreen";
    public const string PrimalLifeforceId = "Metadata/Items/Currency/HarvestSeedBlue";
    public const string SacredLifeforceId = "Metadata/Items/Currency/HarvestSeedBoss";
    public const string CrystallisedRancourId = "Metadata/Items/Currency/HarvestSeedFaridun";

    public sealed record Recipe313(
        string Key,
        string Label,
        string Operation,
        string? Tag,
        (string CurrencyId, int BaseCost)[] Costs);

    public static readonly IReadOnlyList<Recipe313> Recipes =
    [
        new("AnimaHarvestAugmentLife", "Augment a Rare item with a new Life modifier", "augment", "life",
            [(VividLifeforceId, 1500), (SacredLifeforceId, 1)]),
        new("AnimaHarvestRemoveLife", "Remove a random Life modifier from an item", "remove", "life",
            [(VividLifeforceId, 1000)]),
        new("AnimaHarvestRemNonAddLife", "Remove a random non-Life modifier and add a new Life modifier", "rem_non_add", "life",
            [(VividLifeforceId, 1200)]),
        new("AnimaHarvestAugmentFire", "Augment a Rare item with a new Fire modifier", "augment", "fire",
            [(WildLifeforceId, 1500), (SacredLifeforceId, 1)]),
        new("AnimaHarvestAugmentCold", "Augment a Rare item with a new Cold modifier", "augment", "cold",
            [(PrimalLifeforceId, 1500), (SacredLifeforceId, 1)]),
        new("AnimaHarvestAugmentLightning", "Augment a Rare item with a new Lightning modifier", "augment", "lightning",
            [(PrimalLifeforceId, 1500), (SacredLifeforceId, 1)]),
        new("AnimaHarvestAugmentChaos", "Augment a Rare item with a new Chaos modifier", "augment", "chaos",
            [(VividLifeforceId, 1500), (SacredLifeforceId, 1)]),
        new("AnimaHarvestAugmentCrit", "Augment a Rare item with a new Critical modifier", "augment", "critical",
            [(PrimalLifeforceId, 1800), (SacredLifeforceId, 1)]),
        new("AnimaHarvestAugmentSpeed", "Augment a Rare item with a new Speed modifier", "augment", "speed",
            [(VividLifeforceId, 1800), (SacredLifeforceId, 1)]),
        new("AnimaHarvestAugmentInfluence", "Augment an Influenced item with a new Influence modifier", "augment", "influence",
            [(WildLifeforceId, 2500), (SacredLifeforceId, 1), (CrystallisedRancourId, 1)]),
        new("AnimaHarvestReforgeKeepPrefixes", "Reforge a Rare item, keeping all Prefixes", "keep_prefixes", null,
            [(WildLifeforceId, 2000)]),
        new("AnimaHarvestReforgeKeepSuffixes", "Reforge a Rare item, keeping all Suffixes", "keep_suffixes", null,
            [(WildLifeforceId, 2000)]),
        new("AnimaHarvestReforgeMoreLikely", "Reforge a Rare item, being more likely to receive the same modifier types", "more_likely", null,
            [(PrimalLifeforceId, 1200)]),
        new("AnimaHarvestReforgeMuchMoreLikely", "Reforge a Rare item, being much more likely to receive the same modifier types", "much_more_likely", null,
            [(PrimalLifeforceId, 2500)]),
        new("AnimaHarvestFracturePrefix3", "Fracture a random Prefix on an item with at least 3 Prefixes", "fracture_prefix", null,
            [(WildLifeforceId, 5000), (SacredLifeforceId, 1)]),
        new("AnimaHarvestFractureSuffix3", "Fracture a random Suffix on an item with at least 3 Suffixes", "fracture_suffix", null,
            [(WildLifeforceId, 5000), (SacredLifeforceId, 1)]),
        new("AnimaHarvestFractureRandom5", "Fracture a random modifier on an item with at least 5 modifiers", "fracture_random", null,
            [(VividLifeforceId, 3500), (SacredLifeforceId, 1)]),
        new("AnimaHarvestSynthesise", "Synthesise an item, giving random Synthesised implicits", "synthesise", null,
            [(VividLifeforceId, 5000), (SacredLifeforceId, 1), (CrystallisedRancourId, 1)]),
        new("AnimaHarvestLuckyPrefixValues", "Reroll the values of Prefix modifiers (Lucky)", "lucky_prefixes", null,
            [(PrimalLifeforceId, 1500)]),
        new("AnimaHarvestLuckySuffixValues", "Reroll the values of Suffix modifiers (Lucky)", "lucky_suffixes", null,
            [(PrimalLifeforceId, 1500)]),
    ];

    static readonly Dictionary<string, Recipe313> ByKey =
        Recipes.ToDictionary(r => r.Key, StringComparer.OrdinalIgnoreCase);

    sealed record CraftOutcome(uint RemovedId, InventoryItem Changed, List<ItemMoves.Price> Payments);

    public static void Register(string owner, Func<AnimaSettings> getSettings, IModContext mod)
    {
        // Note: LeagueRank 0 interception lives in Leagues/Anima/Source/AnimaLeague.cs so it runs before
        // HarvestModule (ModuleRank 1). We also register a chat command suite for inspection and direct testing.
        GameEvents.Command(owner, "anima_harvest", "/anima_harvest — list 3.13 Horticrafting Station recipes & Lifeforce costs", (conn, _) =>
        {
            double mult = getSettings().HarvestCostMultiplier;
            var p = PlayerOf(conn);
            p.Tell($"[Anima Harvest 3.13] {Recipes.Count} classic crafts (cost x{mult:0.##}):");
            foreach (var r in Recipes)
            {
                string costStr = string.Join(", ", r.Costs.Select(c =>
                    $"{Math.Max(1, (int)Math.Round(c.BaseCost * mult))} {ShortName(c.CurrencyId)}"));
                p.Tell($"  • {r.Key}: {r.Label} [{costStr}]");
            }
            return Task.CompletedTask;
        });

        GameEvents.Command(owner, "anima_harvest_craft", "/anima_harvest_craft <recipeKey> — run a 3.13 Harvest craft on the item in your Horticrafting slot", async (conn, args) =>
        {
            var p = PlayerOf(conn);
            string key = string.Join(' ', args).Trim();
            if (!ByKey.TryGetValue(key, out var recipe))
            {
                await p.Tell($"[Anima Harvest 3.13] Unknown recipe '{key}'. Use /anima_harvest to list keys.");
                return;
            }
            var (ok, message) = await ExecuteOnSlotAsync(conn, recipe, getSettings().HarvestCostMultiplier, sendPacketReply: false, mod);
            await p.Tell($"[Anima Harvest 3.13] {(ok ? "Success" : "Refused")}: {message}");
        });

        mod.Log($"[anima] Harvest313 registered ({Recipes.Count} classic 3.13 recipes ready; native 0x274 intercepted at LeagueRank 0)");
    }

    public static async Task<(bool Ok, string Message)> ExecuteOnSlotAsync(
        Player player, Recipe313 recipe, double costMultiplier, bool sendPacketReply, IModContext? mod)
    {
        var items = ItemsOf(player);
        var stash = PersonalStashOf(player);
        var catalog = ItemsFor(player);

        // Resolve Lifeforce/Sacred/Rancour TypeHashes from catalog.
        var costs = new List<(uint Hash, int Amount)>(recipe.Costs.Length);
        foreach (var (cid, baseAmount) in recipe.Costs)
        {
            var bt = catalog.ById(cid);
            if (bt is null)
            {
                if (sendPacketReply)
                    await Send(player, InstanceHarvest.CraftResult(0), "0x0276 Anima Harvest (missing currency)");
                return (false, $"Currency '{cid}' not found in catalog.");
            }
            int amt = Math.Max(1, (int)Math.Round(baseAmount * Math.Clamp(costMultiplier, 0.0, 10.0)));
            costs.Add((bt.Hash, amt));
        }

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

            var crafted = Apply313(recipe, targets[0].Item, catalog, Random.Shared, out refusal);
            if (crafted is null) return null;

            var payments = new List<ItemMoves.Price>(costs.Count);
            foreach (var (hash, amt) in costs)
            {
                int inInv = items.Count(PlayerInventories.MainInventory, hash);
                int fromInv = Math.Min(amt, inInv);
                var paidInv = fromInv > 0 ? items.Pay(PlayerInventories.MainInventory, hash, fromInv) : null;
                var paidStash = amt > fromInv ? stash.Pay(hash, amt - fromInv) : null;
                payments.Add(new ItemMoves.Price(paidInv, paidStash));
            }

            var changed = items.Change(HarvestSlot, targets[0].Id, _ => crafted);
            if (changed is null)
            {
                refusal = "Item disappeared during craft.";
                return null;
            }
            return new CraftOutcome(targets[0].Id, changed, payments);
        });

        if (sendPacketReply)
            await Send(player, InstanceHarvest.CraftResult(0), $"0x0276 Anima Harvest {recipe.Key}");

        if (outcome is null)
            return (false, refusal ?? "Craft refused.");

        uint invId = PlayerInventories.InventoryId(HarvestSlot);
        await Send(player, InstanceItems.InventoryChange(
            invId, items.NextRevision(HarvestSlot), [outcome.RemovedId], [outcome.Changed]),
            $"Anima Harvest {recipe.Key}: updated item");

        foreach (var payment in outcome.Payments)
        {
            if (payment.Inventory is { } paid)
                await Send(player, InstanceItems.InventoryChange(
                    PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                    items.NextRevision(PlayerInventories.MainInventory),
                    [.. paid.Removed, .. paid.Changed.Select(c => c.Id)],
                    paid.Changed),
                    $"Anima Harvest {recipe.Key}: paid Lifeforce from inventory");
            await SendStashPayment(player, stash, payment.Stash);
        }

        mod?.Log($"[anima] {player.Character.Name} crafted {recipe.Key}");
        return (true, recipe.Label);
    }

    static Item? Apply313(Recipe313 recipe, Item item, ItemCatalog catalog, Random rng, out string? refusal)
    {
        refusal = null;
        if (item.Corrupted || item.Mirrored || item.Split)
        {
            refusal = "Cannot use Harvest crafts on corrupted, mirrored, or split items.";
            return null;
        }
        var baseType = catalog.ByHash(item.TypeHash);
        if (baseType is null)
        {
            refusal = "Unknown item base type.";
            return null;
        }

        var explicits = item.Mods.Where(m => m.Section == ModSection.Explicit).ToList();
        var nonExplicits = item.Mods.Where(m => m.Section != ModSection.Explicit).ToList();
        int fracturedCount = Math.Min(item.FracturedCount, explicits.Count);

        bool HasModId(string needle) =>
            explicits.Any(m => catalog.Mods.ByHash(m.Hash)?.Id.Contains(needle, StringComparison.OrdinalIgnoreCase) == true);

        bool keepPrefixes = HasModId("PrefixesCannotBeChanged");
        bool keepSuffixes = HasModId("SuffixesCannotBeChanged");
        bool noAttack = HasModId("CannotRollAttack");
        bool noCaster = HasModId("CannotRollCaster");

        bool IsProtected(int index)
        {
            if (index < fracturedCount) return true;
            var def = catalog.Mods.ByHash(explicits[index].Hash);
            if (def is null) return true;
            if (keepPrefixes && def.GenerationType == 1) return true;
            if (keepSuffixes && def.GenerationType == 2) return true;
            return false;
        }

        int PrefixCount() => explicits.Count(m => catalog.Mods.ByHash(m.Hash)?.GenerationType == 1);
        int SuffixCount() => explicits.Count(m => catalog.Mods.ByHash(m.Hash)?.GenerationType == 2);

        bool MatchesTag(ModCatalog.Mod def, string? tag)
        {
            if (string.IsNullOrEmpty(tag)) return true;
            if (tag.Equals("influence", StringComparison.OrdinalIgnoreCase))
                return def.Id.Contains("Influence", StringComparison.OrdinalIgnoreCase);
            return def.Tags.Contains(tag);
        }

        ModCatalog.Mod? RollCandidate(string? tag, int? forceGenType, HashSet<ushort> usedHashes)
        {
            int wantDomain = baseType.Class.Contains("Flask", StringComparison.OrdinalIgnoreCase) ? 2
                : baseType.Class.Contains("Jewel", StringComparison.OrdinalIgnoreCase) ? 21 : 1;

            var pool = catalog.Mods.All.Where(m =>
                m.Domain == wantDomain
                && (m.GenerationType == 1 || m.GenerationType == 2)
                && (forceGenType is null || m.GenerationType == forceGenType.Value)
                && m.Level <= Math.Max(1, (int)item.ItemLevel)
                && !usedHashes.Contains(m.Hash)
                && (!noAttack || !m.Tags.Contains("attack"))
                && (!noCaster || !m.Tags.Contains("caster"))
                && MatchesTag(m, tag)
                && !(tag == "influence" && item.Influences == ItemInfluence.None)
                && (m.GenerationType == 1 ? PrefixCount() < 3 : SuffixCount() < 3))
                .ToList();

            return pool.Count == 0 ? null : pool[rng.Next(pool.Count)];
        }

        switch (recipe.Operation)
        {
            case "augment":
            {
                if (item.Rarity != ItemRarity.Rare) { refusal = "Requires a Rare item."; return null; }
                var used = explicits.Select(m => m.Hash).ToHashSet();
                var candidate = RollCandidate(recipe.Tag, null, used);
                if (candidate is null) { refusal = $"No open affix slot or eligible '{recipe.Tag}' modifier."; return null; }
                explicits.Add(candidate.Roll(ModSection.Explicit, rng));
                return item with { Mods = [.. nonExplicits, .. explicits] };
            }

            case "remove":
            {
                var candidates = Enumerable.Range(0, explicits.Count)
                    .Where(i => !IsProtected(i) && catalog.Mods.ByHash(explicits[i].Hash) is { } d && MatchesTag(d, recipe.Tag))
                    .ToList();
                if (candidates.Count == 0) { refusal = $"No removable '{recipe.Tag}' modifier found."; return null; }
                explicits.RemoveAt(candidates[rng.Next(candidates.Count)]);
                return item with { Mods = [.. nonExplicits, .. explicits] };
            }

            case "rem_non_add":
            {
                if (item.Rarity != ItemRarity.Rare) { refusal = "Requires a Rare item."; return null; }
                var removable = Enumerable.Range(0, explicits.Count)
                    .Where(i => !IsProtected(i) && catalog.Mods.ByHash(explicits[i].Hash) is { } d && !MatchesTag(d, recipe.Tag))
                    .ToList();
                if (removable.Count == 0) { refusal = $"No removable non-'{recipe.Tag}' modifier found."; return null; }
                explicits.RemoveAt(removable[rng.Next(removable.Count)]);
                var used = explicits.Select(m => m.Hash).ToHashSet();
                var candidate = RollCandidate(recipe.Tag, null, used);
                if (candidate is null) { refusal = $"No eligible '{recipe.Tag}' modifier available."; return null; }
                explicits.Add(candidate.Roll(ModSection.Explicit, rng));
                return item with { Mods = [.. nonExplicits, .. explicits] };
            }

            case "keep_prefixes":
            case "keep_suffixes":
            {
                if (item.Rarity != ItemRarity.Rare) { refusal = "Requires a Rare item."; return null; }
                int keepGen = recipe.Operation == "keep_prefixes" ? 1 : 2;
                int rollGen = keepGen == 1 ? 2 : 1;
                var kept = explicits.Where((m, idx) => idx < fracturedCount || catalog.Mods.ByHash(m.Hash)?.GenerationType == keepGen).ToList();
                explicits = kept;
                int targetNew = rng.Next(1, 4);
                var used = explicits.Select(m => m.Hash).ToHashSet();
                for (int i = 0; i < targetNew; i++)
                {
                    var next = RollCandidate(null, rollGen, used);
                    if (next is null) break;
                    used.Add(next.Hash);
                    explicits.Add(next.Roll(ModSection.Explicit, rng));
                }
                return item with { Mods = [.. nonExplicits, .. explicits] };
            }

            case "more_likely":
            case "much_more_likely":
            {
                if (item.Rarity != ItemRarity.Rare) { refusal = "Requires a Rare item."; return null; }
                var biasTags = explicits
                    .SelectMany(m => catalog.Mods.ByHash(m.Hash)?.Tags ?? (IEnumerable<string>)Array.Empty<string>())
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                explicits = explicits.Where((_, idx) => IsProtected(idx)).ToList();
                int rolls = recipe.Operation == "much_more_likely" ? 5 : 4;
                var used = explicits.Select(m => m.Hash).ToHashSet();
                for (int i = 0; i < rolls; i++)
                {
                    string? tag = biasTags.Count > 0 && rng.Next(100) < (recipe.Operation == "much_more_likely" ? 80 : 55)
                        ? biasTags.ElementAt(rng.Next(biasTags.Count)) : null;
                    var next = RollCandidate(tag, null, used) ?? RollCandidate(null, null, used);
                    if (next is null) break;
                    used.Add(next.Hash);
                    explicits.Add(next.Roll(ModSection.Explicit, rng));
                }
                return item with { Mods = [.. nonExplicits, .. explicits] };
            }

            case "fracture_prefix":
            case "fracture_suffix":
            case "fracture_random":
            {
                if (item.FracturedCount > 0 || item.Influences != ItemInfluence.None || item.Synthesised)
                {
                    refusal = "Cannot fracture an already fractured, influenced, or synthesised item.";
                    return null;
                }
                List<int> pool;
                if (recipe.Operation == "fracture_prefix")
                {
                    pool = Enumerable.Range(0, explicits.Count).Where(i => catalog.Mods.ByHash(explicits[i].Hash)?.GenerationType == 1).ToList();
                    if (pool.Count < 3) { refusal = "Requires at least 3 Prefixes."; return null; }
                }
                else if (recipe.Operation == "fracture_suffix")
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
                // Wire invariant: the first FracturedCount explicit mods are fractured.
                explicits.Insert(0, chosen);
                return item with { Mods = [.. nonExplicits, .. explicits], FracturedCount = 1 };
            }

            case "synthesise":
            {
                if (item.Influences != ItemInfluence.None || item.FracturedCount > 0 || item.Synthesised)
                {
                    refusal = "Cannot synthesise an influenced, fractured, or already synthesised item.";
                    return null;
                }
                int implicitCount = rng.Next(100) < 10 ? 3 : rng.Next(100) < 30 ? 2 : 1;
                var synthPool = catalog.Mods.All
                    .Where(m => m.Id.Contains("SynthesisImplicit", StringComparison.OrdinalIgnoreCase) && m.Domain == 1)
                    .ToList();
                if (synthPool.Count == 0)
                {
                    refusal = "No Synthesis implicit mods found in catalog.";
                    return null;
                }
                var nonImplicits = item.Mods.Where(m => m.Section != ModSection.Implicit).ToList();
                var newImplicits = new List<ItemMod>(implicitCount);
                var used = new HashSet<ushort>();
                for (int i = 0; i < implicitCount; i++)
                {
                    var sm = synthPool[rng.Next(synthPool.Count)];
                    if (used.Add(sm.Hash))
                        newImplicits.Add(sm.Roll(ModSection.Implicit, rng));
                }
                return item with { Mods = [.. newImplicits, .. nonImplicits], Synthesised = true };
            }

            case "lucky_prefixes":
            case "lucky_suffixes":
            {
                int targetGen = recipe.Operation == "lucky_prefixes" ? 1 : 2;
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
                if (!touched) { refusal = $"No {(targetGen == 1 ? "Prefix" : "Suffix")} modifiers to reroll."; return null; }
                return item with { Mods = [.. nonExplicits, .. explicits] };
            }

            default:
                refusal = $"Unsupported operation '{recipe.Operation}'.";
                return null;
        }
    }

    static string ShortName(string id) => id switch
    {
        VividLifeforceId => "Vivid",
        WildLifeforceId => "Wild",
        PrimalLifeforceId => "Primal",
        SacredLifeforceId => "Sacred",
        CrystallisedRancourId => "Rancour",
        _ => id,
    };
}
