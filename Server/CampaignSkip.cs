using GameServer.Core.Protocol.Instance;

/// <summary>
/// Skips the campaign for new characters in the Anima league:
/// - Starts at level 65 in Karui Shores (2_11_endgame_town)
/// - Applies Kitava's -60% resistance penalty (a5q6 + EndGameAvailable)
/// - Awards 88 passive skill points (all campaign books completed at Lv 65) and 8 ascendancy points (Uber Lab)
/// - Unlocks all campaign waypoints + Karui Shores, all Pantheon gods &amp; soul upgrades, and all Crafting Bench recipes
/// - Equips max-rolled Goldrim, Tabula Rasa, Seven-League Step, and 2x Le Heup of All
/// - Places 4x Tier 1 maps (3.29 MapKeyTier1) and starter currency scrolls in inventory
/// </summary>
public static class CampaignSkip
{
    public const string KaruiShoresAreaId = "2_11_endgame_town";
    public const string HarvestStationType = "Metadata/MiscellaneousObjects/Harvest/CraftingSilo_Hideout";
    public const string HarvestSkinStationType = "Metadata/MiscellaneousObjects/Harvest/Mtx/TreeHorticraftingStation";
    public const int StartingLevel = 65;
    const string SkipAppliedKey = "animaleague:campaign_skipped:v1";

    // Kingsmarch is disabled in Anima League (no Core/Content/Settlers module).
    // Dismiss Johan's town intro without setting VillageKingsmarchUnlocked (LQF 608), which would spawn him in the hideout.
    const int LqfJohanTownIntro = 685;
    static readonly string[] JohanIntroQuestFlags = ["JohanIntroTownSeen", "Met-Johan"];
    static readonly HashSet<string> JohanNpcIds = new(StringComparer.OrdinalIgnoreCase)
    {
        "Metadata/NPC/League/Kalguur/VillageMayor",
        "Metadata/NPC/League/Kalguur/VillageMayorTown",
        "Metadata/NPC/League/Kalguur/VillageMayorHideout",
    };
    const string KingsmarchDisabledMessage =
        "Kingsmarch is disabled in Anima League. Use the Kalguur Recombinator in your hideout instead.";

    static readonly string[] CoreCampaignFlags =
    [
        // Act 5 & Act 10 Kitava completion (-60% resistance penalty, endgame unlock, Pantheon upgrades active)
        "a5q6-CompletedBoss",
        "a5q6-KitavaDead",
        "a10q3-CompletedBoss",
        "a10q3-KitavaDead",
        Quests.EndGameAvailable,
        "SinOnKitavaDead",
        "A10LillySailedAway",
        // Bandit choice (Eramir +1 passive point — all three bandit lords killed)
        "a2b-KilledDexBandit",
        "a2b-KilledIntBandit",
        "a2b-KilledStrBandit",
        "a2b-DeliveredAmulets",
        "a2q7-RewardEramir",
        "a2q7-Finished",
        "a2q7-QuestRewardTaken",
        // Act 2 Vaal Oversoul completion (clears Act 2 darkness / black tendrils overlay)
        "a2q8-PlacedApex",
        "a2q8-KilledShadowMonster",
        "FinishedVaalOversoulQuest",
        // Lab completion markers (verified from IzaroFights.cs / QuestStaticRewards rows 34-37)
        "LabyrinthKilledIzaro",
        "LabyrinthComplete1",
        "LabyrinthComplete2",
        "LabyrinthComplete3",
        "LabyrinthCompleteMaps",
    ];

    static readonly HashSet<string> BlockedCampaignFlags = new(StringComparer.OrdinalIgnoreCase)
    {
        // Never grant competing bandit ally rewards (Kraityn +8% MS, Alira +15% all res, Oak +40 life).
        "a2q1-QuestRewardTaken",
        "a2q2-QuestRewardTaken",
        "a2q3-QuestRewardTaken",
        "a2b-DexAlly",
        "a2b-IntAlly",
        "a2b-StrAlly",
    };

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
            await EnsureHideoutStationUnlocksAsync(player);
            await EnsureJohanIntroDismissedAsync(player);
            await EnsureCampaignSkippedAsync(player, mod);
        });

        // Intercept clicking Johan (Karui Shores, Kingsmarch, or Hideout) so his dialogue and
        // "Invite to Hideout" option never open.
        GameEvents.NpcTalk.Add(owner, async (player, _, npc) =>
        {
            if (!JohanNpcIds.Contains(npc.Npc.Id))
                return false;
            await PlayerOf(player).Tell(KingsmarchDisabledMessage);
            return true;
        });

        // Ensure Horticrafting Station is present even in already-generated hideout instances
        // (HarvestModule.StationOf automatically picks up editorKey "harvest").
        GameEvents.ClientReady.Add(owner, async player =>
        {
            if (HideoutCatalog.ByArea(player.Layout.Hash) is null)
                return;
            if (HasHarvestStationInArea(player))
                return;
            await WorldOf(player).SpawnHideoutStation(
                HideoutSlot.Large, HarvestStationType, "harvest", "Horticrafting Station");
        });

        // Remind unascended characters once when entering hideout that /ascend opens the native selector.
        GameEvents.HideoutReady.Add(owner, async player =>
        {
            var progress = player.Character.MainAscendancy;
            if (progress is { Selection: null, EarnedPoints: > 0 })
                await PlayerOf(player).Tell($"[Anima] You have {progress.EarnedPoints} Ascendancy point(s) ready — use /anima ascend here in your hideout to choose your Ascendancy class.");
        });
    }

    /// <summary>Open the native Ascendancy Class Selector (S->C 0x007b kind 0x0a) in the hideout.</summary>
    public static async Task HandleAscendCommandAsync(Player conn)
    {
        var p = PlayerOf(conn);
        if (HideoutCatalog.ByArea(conn.Layout.Hash) is null)
        {
            await p.Tell("[Anima] Go to your hideout first, then run /anima ascend to choose your Ascendancy class.");
            return;
        }
        var progress = conn.Character.MainAscendancy;
        if (progress.Selection is { } current)
        {
            await p.Tell($"[Anima] You have already chosen {current.Id}. To change Ascendancy class, use the Altar of Ascendancy in the Labyrinth.");
            return;
        }
        if (progress.EarnedPoints <= 0)
        {
            await p.Tell("[Anima] You have no earned Ascendancy points yet.");
            return;
        }
        await Send(conn, InstanceWaypoints.OpenUi(InstanceWaypoints.AscendancySelectUi), "0x007b Anima /anima ascend class selector");
    }

    static async Task EnsureHideoutStationUnlocksAsync(Player player)
    {
        var missing = new List<int>(2);
        if (!player.Character.HasLeagueQuestFlag(Quests.League.HarvestOshabiIntroduced))
            missing.Add(Quests.League.HarvestOshabiIntroduced);
        if (!player.Character.HasLeagueQuestFlag(Recombinator.LqfRecombinatorUnlocked))
            missing.Add(Recombinator.LqfRecombinatorUnlocked);
        if (missing.Count > 0)
            await WorldOf(player).SetLeagueQuestFlagsAsync(missing, on: true);
    }

    static async Task EnsureJohanIntroDismissedAsync(Player player)
    {
        var missingQfs = JohanIntroQuestFlags
            .Where(f => !player.Character.HasQuestFlag(f))
            .ToList();
        if (missingQfs.Count > 0)
            await WorldOf(player).SetQuestFlagsAsync(missingQfs, on: true);
        if (!player.Character.HasLeagueQuestFlag(LqfJohanTownIntro))
            await WorldOf(player).SetLeagueQuestFlagsAsync([LqfJohanTownIntro], on: true);
    }

    static bool HasHarvestStationInArea(Player player)
    {
        foreach (var (id, entry) in player.HideoutEditor.All())
            if (entry.Key == "harvest" && player.Area.Objects.Has(id))
                return true;
        List<uint>? candidates = null;
        lock (player.HideoutDoodads)
            foreach (var (id, doodad) in player.HideoutDoodads)
                if (doodad.Type == HarvestStationType || doodad.Type == HarvestSkinStationType)
                    (candidates ??= []).Add(id);
        if (candidates is not null)
            foreach (uint id in candidates)
                if (player.Area.Objects.Has(id))
                    return true;
        return false;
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

            // Include ONLY standard campaign Book of Skill / refund quest flags (a1q*..a10q*).
            // Excluding Descent2Reward*, EndlessDelvePassiveRewards*, and EndlessHeistPassiveRewards*
            // prevents +56 extra passive points (144 vs 88) and 3x stacked Kitava afflictions (-180% vs -60%).
            var blockedRewardFlags = new HashSet<string>(BlockedCampaignFlags, StringComparer.OrdinalIgnoreCase);
            if (QuestStaticRewards.Default is { } staticRewards)
                foreach (var reward in staticRewards.Rewards)
                {
                    if (IsStandardCampaignRewardFlag(reward.Flag))
                        questFlags.Add(reward.Flag);
                    else if (!questFlags.Contains(reward.Flag))
                        blockedRewardFlags.Add(reward.Flag);
                }

            // Mark every standard Act 1-10 quest (plus Epilogue transition/reward steps A11q0/a10q3a11)
            // complete using its QuestStates Order 0 row so the World panel shows all quests finished
            // with no lingering "Talk to X for a reward" prompts or orange quest markers.
            AddCampaignCompletionFlags(questFlags, blockedRewardFlags);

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

            // 8. Equip max-rolled starter uniques + grant starter currencies & 4x T1 maps.
            await GrantStarterItemsAsync(player, mod);

            await world.RefreshStats();
            await PlayerOf(player).Tell("[Anima] Welcome to Karui Shores! Campaign skipped (Lv 65, 88 passives, 8 ascendancy pts, all Pantheons, Waypoints, and Crafting Bench recipes unlocked).");
        }
        catch (Exception ex)
        {
            mod.Log($"[anima] campaign skip failed for {player.Character.Name}: {ex}");
        }
    }

    static bool IsStandardCampaignRewardFlag(string? flag)
    {
        if (string.IsNullOrEmpty(flag) || flag.Length < 5 || flag[0] != 'a' || !char.IsDigit(flag[1]))
            return false;
        return flag.EndsWith("-UsedRewardBook", StringComparison.OrdinalIgnoreCase)
            || flag.Equals("a2q7-QuestRewardTaken", StringComparison.OrdinalIgnoreCase);
    }

    static bool IsStandardCampaignQuest(string? questId)
    {
        if (string.IsNullOrEmpty(questId))
            return false;
        if (questId.Equals("A11q0", StringComparison.OrdinalIgnoreCase)
            || questId.Equals("a10q3a11", StringComparison.OrdinalIgnoreCase))
            return true;
        if (questId.StartsWith("labyrinth_a", StringComparison.OrdinalIgnoreCase))
            return true;
        // Match a<act>q<n>... for acts 1..10 (e.g. a1q1, a5q1a, a10q6).
        if (questId.Length >= 4 && (questId[0] == 'a' || questId[0] == 'A') && char.IsDigit(questId[1]))
        {
            int idx = 2;
            if (questId[1] == '1' && questId.Length >= 5 && questId[2] == '0')
                idx = 3;
            return questId[idx] == 'q' || questId[idx] == 'Q';
        }
        return false;
    }

    static void AddCampaignCompletionFlags(HashSet<string> questFlags, HashSet<string> blockedFlags)
    {
        var states = QuestStates.Default;
        if (states is null) return;

        bool IsAllowed(string flag) =>
            !string.IsNullOrEmpty(flag)
            && !blockedFlags.Contains(flag)
            && !states.IsSession(flag);

        for (int act = 1; act <= 11; act++)
        {
            foreach (string questId in states.QuestsOfAct(act))
            {
                if (!IsStandardCampaignQuest(questId)) continue;
                // Bandit choice is already pinned to Eramir in CoreCampaignFlags.
                if (questId.Equals("a2q7", StringComparison.OrdinalIgnoreCase)) continue;
                if (states.Complete(questId, questFlags.Contains)) continue;

                var candidates = states.Of(questId)
                    .Where(s => s.Order == 0 && s.LeaguePresent.Count == 0 && s.Present.All(IsAllowed))
                    .OrderBy(s => s.Missing.Any(questFlags.Contains) ? 1 : 0)
                    .ThenBy(s => s.Present.Count)
                    .ToList();

                var chosen = candidates.FirstOrDefault();
                if (chosen is null) continue;
                // Skip rows that contradict flags already chosen (e.g. competing bandit help endings a2q1/a2q2/a2q3).
                if (chosen.Missing.Any(questFlags.Contains)) continue;

                foreach (string flag in chosen.Present)
                    questFlags.Add(flag);
            }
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

        const string Tier1MapKeyId = "Metadata/Items/Maps/MapKeyTier1";
        if (items.ById(Tier1MapKeyId) is { } tier1Key)
        {
            for (int copy = 0; copy < 4 && cursor < 60; copy++)
            {
                var mapItem = ItemCatalog.Create(tier1Key) with
                {
                    ItemLevel = 68,
                    Identified = true,
                };
                await PutGridAsync(player, inv, mapItem, cursor++, Tier1MapKeyId);
            }
        }
        else
        {
            mod.Log($"[anima] starter map base not found: {Tier1MapKeyId}");
        }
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
