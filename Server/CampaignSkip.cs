using GameServer.Core.Protocol.Instance;

/// <summary>
/// Skips the campaign for new characters in the Anima league:
/// - Starts at level 65 in Karui Shores (2_11_endgame_town)
/// - Applies Kitava's -60% resistance penalty (a5q6 + EndGameAvailable)
/// - Awards 88 passive skill points (all campaign books completed at Lv 65) and 8 ascendancy points (Uber Lab)
/// - Unlocks all campaign waypoints + Karui Shores, all Pantheon gods &amp; soul upgrades, and all Crafting Bench recipes
/// - Equips max-rolled Goldrim, Tabula Rasa, Seven-League Step, and 2x Le Heup of All
/// - Places 2x of every Tier 1 map and starter currency scrolls in inventory
/// </summary>
public static class CampaignSkip
{
    public const string KaruiShoresAreaId = "2_11_endgame_town";
    public const int StartingLevel = 65;
    const string SkipAppliedKey = "animaleague:campaign_skipped:v1";

    static readonly string[] CoreCampaignFlags =
    [
        // Act 5 & Act 10 Kitava completion (-60% resistance penalty, endgame unlock, Pantheon upgrades active)
        "a5q6-CompletedBoss",
        "a5q6-KitavaDead",
        "a10q3-CompletedBoss",
        "a10q3-KitavaDead",
        Quests.EndGameAvailable,
        // Bandit choice (Eramir +1 passive point)
        "a2q7-RewardEramir",
        "a2q7-Finished",
        // Lab completion markers
        "LabyrinthNormal",
        "LabyrinthCruel",
        "LabyrinthMerciless",
        "LabyrinthEternal",
    ];

    static readonly (string Id, int Amount)[] StarterCurrencies =
    [
        ("Metadata/Items/Currency/CurrencyUpgradeToRare", 10),         // Orb of Alchemy
        ("Metadata/Items/Currency/CurrencyUpgradeRandomly", 10),       // Orb of Chance
        ("Metadata/Items/Currency/CurrencyUpgradeToMagic", 10),        // Orb of Transmutation
        ("Metadata/Items/Currency/CurrencyIdentification", 10),        // Scroll of Wisdom
        ("Metadata/Items/Currency/CurrencyPortal", 10),                // Portal Scroll
    ];

    static readonly (byte Slot, string UniqueName)[] StarterGear =
    [
        (PlayerInventories.Helmet, "Goldrim"),
        (PlayerInventories.BodyArmour, "Tabula Rasa"),
        (PlayerInventories.Boots, "Seven-League Step"),
        (PlayerInventories.Ring1, "Le Heup of All"),
        (PlayerInventories.Ring2, "Le Heup of All"),
    ];

    public static void Register(string owner, IModContext mod)
    {
        GameEvents.CharacterCreated.Add(owner, ctx =>
        {
            ctx.StartingAreaId = KaruiShoresAreaId;
            ctx.StartingLevel = StartingLevel;
            ctx.SuppressStartKit = true;
            return Task.CompletedTask;
        });

        GameEvents.PlayerEntered.Add(owner, async player =>
        {
            await EnsureCampaignSkippedAsync(player, mod);
        });
    }

    static async Task EnsureCampaignSkippedAsync(Player player, IModContext mod)
    {
        var world = WorldOf(player);
        if (world.CharacterData.Get(SkipAppliedKey) == "1")
            return;

        // 1. Mark character initialized atomically first so reconnects never double-grant starter gear/maps.
        if (!world.CharacterData.Change(SkipAppliedKey, cur => cur == "1" ? null : "1"))
            return;

        try
        {
            // 2. Ensure level 65 (in case character was created while mod was unloaded or re-entered fresh).
            if (PlayerOf(player).Level < StartingLevel)
                await world.SetLevelAsync(StartingLevel, "Anima campaign skip");

            // 3. Grant campaign/Kitava flags + all Pantheon gods & soul upgrades.
            var questFlags = new HashSet<string>(CoreCampaignFlags, StringComparer.OrdinalIgnoreCase);
            foreach (var god in PantheonCatalog.Default.Gods)
            {
                if (!god.Disabled && god.UnlockFlag is { Length: > 0 } unlockFlag)
                    questFlags.Add(unlockFlag);
                foreach (var (flag, _) in god.Upgrades)
                    if (!string.IsNullOrEmpty(flag))
                        questFlags.Add(flag);
            }
            foreach (var soul in PantheonCatalog.Default.Souls)
                if (!string.IsNullOrEmpty(soul.UpgradeFlag))
                    questFlags.Add(soul.UpgradeFlag);

            // Include all campaign Book of Skill / refund quest flags from QuestStaticRewards.
            if (QuestStaticRewards.Default is { } staticRewards)
                foreach (var reward in staticRewards.Rewards)
                    if (!string.IsNullOrEmpty(reward.Flag))
                        questFlags.Add(reward.Flag);

            await world.SetQuestFlagsAsync(questFlags, on: true);

            // 4. Grant all Crafting Bench recipe unlocks via LeagueQuestFlags.
            var benchFlags = new HashSet<int>();
            foreach (var recipe in Bench.All)
                foreach (var flagId in recipe.Unlocks)
                    benchFlags.Add(flagId);
            if (benchFlags.Count > 0)
                await world.SetLeagueQuestFlagsAsync(benchFlags, on: true);

            // 5. Grant all campaign waypoints + Karui Shores.
            var waypointIds = WaypointCatalog.Areas.Entries
                .Where(a => !a.Id.StartsWith("Map", StringComparison.OrdinalIgnoreCase))
                .Select(a => a.Id)
                .Append(KaruiShoresAreaId)
                .Distinct(StringComparer.OrdinalIgnoreCase);
            await world.GrantWaypointsAsync(waypointIds, "Anima campaign skip");

            // 6. Award all 4 Labyrinth tiers (8 ascendancy points).
            await world.AwardAscendancyAsync(AscendancyRules.AwardKeys);

            // 7. Grant starter passive refund points (all campaign refund books = 20).
            if (world.RefundPoints < 20)
                await world.SetRefundPointsAsync(20);

            // 8. Equip max-rolled starter uniques + grant starter currencies & 2x each T1 map.
            await GrantStarterItemsAsync(player, mod);

            await world.RefreshStats();
            await PlayerOf(player).Tell("[Anima] Welcome to Karui Shores! Campaign skipped (Lv 65, 88 passives, 8 ascendancy pts, all Pantheons, Waypoints, and Crafting Bench recipes unlocked).");
        }
        catch (Exception ex)
        {
            mod.Log($"[anima] campaign skip failed for {player.Character.Name}: {ex}");
        }
    }

    static async Task GrantStarterItemsAsync(Player player, IModContext mod)
    {
        var items = ItemsFor(player);
        var inv = ItemsOf(player);
        var rng = Random.Shared;

        // Equip max-rolled unique starter items (Tabula Rasa gets 6 white linked sockets).
        foreach (var (slot, uniqueName) in StarterGear)
        {
            if (inv.Items(slot).Count > 0) continue;
            var def = UniquesFor(player).Find(uniqueName);
            if (def is null)
            {
                mod.Log($"[anima] starter unique not found: {uniqueName}");
                continue;
            }
            var created = UniquesFor(player).Create(def, rng);
            if (created is null) continue;
            created = MaximizeUniqueRolls(created, items.Mods);
            if (uniqueName == "Tabula Rasa")
                created = EnsureTabulaSockets(created);

            var placed = inv.Add(slot, 0, 0, created);
            await Send(player, InstanceItems.InventoryChange(
                PlayerInventories.InventoryId(slot), inv.NextRevision(slot), [], [placed]),
                $"Anima starter equip {uniqueName}");
        }

        // Pack starter currencies & 2x each T1 map cleanly into the 12x5 main inventory grid.
        int cursor = 0;
        foreach (var (currencyId, amount) in StarterCurrencies)
        {
            var type = items.ById(currencyId);
            if (type is null || cursor >= 60) continue;
            var stack = ItemCatalog.Create(type) with
            {
                StackSize = (ushort)Math.Min(amount, Math.Max(1, (int)type.MaxStack)),
                ItemLevel = (byte)StartingLevel,
            };
            await PutGridAsync(player, inv, stack, cursor++, currencyId);
        }

        foreach (var mapBase in FindTier1Maps(items))
        {
            for (int copy = 0; copy < 2 && cursor < 60; copy++)
            {
                var mapItem = ItemCatalog.Create(mapBase) with
                {
                    ItemLevel = 68,
                    Identified = true,
                };
                await PutGridAsync(player, inv, mapItem, cursor++, mapBase.Id);
            }
        }
    }

    static IEnumerable<ItemCatalog.BaseType> FindTier1Maps(ItemCatalog catalog)
    {
        var t1Rows = new HashSet<int>();
        if (GameServer.Core.ClientTables.TableOrNull("Maps") is { } mapsTable)
        {
            foreach (var row in mapsTable)
            {
                if (row.IntOrNull("Tier") == 1 && row.IntOrNull("BaseItemTypesKey") is { } baseRow)
                    t1Rows.Add(baseRow);
            }
        }
        return catalog.All
            .Where(t => t.Class == "Map" && t1Rows.Contains(t.Row))
            .OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase);
    }

    static async Task PutGridAsync(Player player, PlayerInventories inv, Item item, int slotIndex, string label)
    {
        byte x = (byte)(slotIndex % 12);
        byte y = (byte)(slotIndex / 12);
        var placed = inv.Add(PlayerInventories.MainInventory, x, y, item);
        await Send(player, InstanceItems.InventoryChange(
            PlayerInventories.InventoryId(PlayerInventories.MainInventory),
            inv.NextRevision(PlayerInventories.MainInventory), [], [placed]),
            $"Anima starter item {label}");
    }

    public static Item MaximizeUniqueRolls(Item item, ModCatalog mods)
    {
        var maxed = new List<ItemMod>(item.Mods.Count);
        foreach (var m in item.Mods)
        {
            var def = mods.ByHash(m.Hash);
            if (def is null || m.Values.Count == 0)
            {
                maxed.Add(m);
                continue;
            }
            var vals = new int[m.Values.Count];
            for (int i = 0; i < vals.Length && i < def.Stats.Count; i++)
            {
                int maxVal = def.Stats[i].Max;
                int minVal = def.Stats[i].Min;
                vals[i] = maxVal >= minVal ? maxVal : m.Values[i];
            }
            maxed.Add(m with { Values = vals });
        }
        return item with { Mods = maxed };
    }

    static Item EnsureTabulaSockets(Item tabula)
    {
        if (tabula.Sockets.Count == 6
            && tabula.Sockets.All(s => s.Colour == SocketColour.White)
            && tabula.Links is { Count: 1 } links && links[0] == 6)
            return tabula;
        var sixWhite = Enumerable.Range(0, 6)
            .Select(_ => new ItemSocket(SocketColour.White))
            .ToArray();
        return tabula with { Sockets = sixWhite, Links = [6] };
    }
}
