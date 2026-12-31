using System.Collections.Concurrent;
using GameServer.Core.Protocol.Instance;

/// <summary>
/// Hosts the Kalguur Recombinator bench at <see cref="HideoutSlot.Small"/> (free because Heist is removed;
/// zero collision with Harvest on Large, Breach on Small2, or Necropolis on Small4).
/// <para>
/// Implements Sentinel-era (3.18) favorable recombination rules:
///   - Output base is always the second / right-most item.
///   - Allows legacy, lost, influenced, fractured, and synthesised items/mods.
///   - Allows double-exclusive mods and multimod blocking.
///   - Crucible tree rule (for coexisting <c>crucible</c> mod):
///       * 0 trees -> output has no tree
///       * 1 tree  -> output ALWAYS keeps that tree (regardless of side)
///       * 2 trees -> combine REFUSED (cannot hold 2 trees)
///   - Gold-only cost scaling by item level and total mod count (no Kingsmarch dust!).
///     Since <c>VillageSharedConstants</c> is not patchable via LECE, opening the bench sends a
///     virtual <c>MagicDust</c> (row 20) balance via <c>FullVillageState</c> so the client UI never
///     blocks recombination while the server charges gold only.
/// </para>
/// </summary>
public static class Recombinator
{
    public const string RecombinatorStationType = "Metadata/MiscellaneousObjects/Settlers/RecombinatingBench";
    public const int LqfRecombinatorUnlocked = 1578; // VillageKingsmarchRecombinatorUnlocked
    const string CrucibleTreeKey = "crucible.tree";
    const string WindowName = "anima-recombinator";
    const int MagicDustResourceRow = 20;
    const uint VirtualDustBalance = 666_666u;

    static readonly ConcurrentDictionary<Player, uint> StationIds = new();

    // Sentinel 3.18 mod-count probability weights per affix side (index = pool size N, 0..6).
    static readonly double[][] SentinelCountProbs =
    [
        [1.00, 0.00, 0.00, 0.00], // N=0
        [0.41, 0.59, 0.00, 0.00], // N=1: 59% 1 mod
        [0.00, 0.67, 0.33, 0.00], // N=2: 67% 1 mod, 33% 2 mods
        [0.00, 0.30, 0.50, 0.20], // N=3: favorable Sentinel 3.18 weighting
        [0.00, 0.10, 0.55, 0.35], // N=4
        [0.00, 0.00, 0.30, 0.70], // N=5
        [0.00, 0.00, 0.15, 0.85], // N=6
    ];

    static InstanceVillage.VillageStateSnapshot BuildVirtualVillageSnapshot(uint gold)
    {
        var resources = new uint[InstanceVillage.ResourceCount];
        resources[MagicDustResourceRow] = VirtualDustBalance;
        ulong now = (ulong)DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return new InstanceVillage.VillageStateSnapshot(
            Resources: resources,
            ProductionProgress: new uint[InstanceVillage.ProductionCount],
            GoldInTreasury: gold,
            GoldBurnRemainderOrTicks: 0,
            FarmPlotCropResource: [],
            ShipTimers: [],
            MapDevices: [],
            DisenchantTimer: default,
            NibbleLo: 0,
            NibbleHi: 0,
            StateTimestamp: now,
            ShipKidnapSlot1Based: 0,
            ShipKidnapFlag: 0,
            MapKidnapSlot1Based: 0,
            MapKidnapFlag: 0,
            ServerNowSeconds: now);
    }

    static bool HasRecombinatorInArea(Player player)
    {
        foreach (var (id, entry) in player.HideoutEditor.All())
            if (entry.Key == WindowName && player.Area.Objects.Has(id))
                return true;
        List<uint>? candidates = null;
        lock (player.HideoutDoodads)
            foreach (var (id, doodad) in player.HideoutDoodads)
                if (string.Equals(doodad.Type, RecombinatorStationType, StringComparison.OrdinalIgnoreCase))
                    (candidates ??= []).Add(id);
        if (candidates is not null)
            foreach (uint id in candidates)
                if (player.Area.Objects.Has(id))
                    return true;
        return false;
    }

    static bool IsRecombinatorObject(Player player, uint targetId)
    {
        if (StationIds.TryGetValue(player, out uint stationId) && targetId == stationId)
            return true;
        if (player.HideoutEditor.TryGet(targetId, out var entry) && entry.Key == WindowName && player.Area.Objects.Has(targetId))
            return true;
        lock (player.HideoutDoodads)
            if (player.HideoutDoodads.TryGetValue(targetId, out var doodad)
                && string.Equals(doodad.Type, RecombinatorStationType, StringComparison.OrdinalIgnoreCase)
                && player.Area.Objects.Has(targetId))
                return true;
        return false;
    }

    static async Task EnsureRecombinatorSpawnedAsync(Player player, IModContext mod)
    {
        if (HideoutCatalog.ByArea(player.Layout.Hash) is null)
            return;
        if (HasRecombinatorInArea(player))
            return;
        if (await WorldOf(player).SpawnHideoutStation(
            HideoutSlot.Small, RecombinatorStationType, WindowName, "Kalguur Recombinator") is uint id)
        {
            StationIds[player] = id;
        }
        else
        {
            mod.Log($"[anima] failed to spawn Recombinator station '{RecombinatorStationType}' in hideout {player.Layout.Id}");
        }
    }

    public static void Register(string owner, Func<AnimaSettings> getSettings, IModContext mod)
    {
        // Attach VillageRules (0x9b) in the 0x1d area header in hideouts (matching Settlers' own path)
        // so the client initializes its MagicDust & treasury balances before the Recombinator window opens.
        GameEvents.AreaRuleset.Add(owner, player =>
            HideoutCatalog.ByArea(player.Layout.Hash) is not null
                ? (InstanceVillage.RulesetRow, null)
                : null);

        // Spawn the Recombinator bench in HideoutSlot.Small (previously Heist Locker, now free).
        GameEvents.HideoutReady.Add(owner, async player =>
        {
            await EnsureRecombinatorSpawnedAsync(player, mod);
        });

        // Fallback for already-generated hideout instances (e.g. after mod update/reload) + initial dust sync.
        GameEvents.ClientReady.Add(owner, async player =>
        {
            if (HideoutCatalog.ByArea(player.Layout.Hash) is null)
                return;
            await EnsureRecombinatorSpawnedAsync(player, mod);
            await Send(player, InstanceVillage.FullVillageState(BuildVirtualVillageSnapshot(WorldOf(player).Gold)),
                "0x02c9 initial virtual MagicDust (666,666) for Anima Recombinator");
        });

        GameEvents.PlayerLeaving.Add(owner, (player, reason) =>
        {
            _ = reason;
            StationIds.TryRemove(player, out _);
            return Task.CompletedTask;
        });

        // Open the native Recombinator UI when clicked (Settlers module is removed).
        GameEvents.ObjectUse.Add(owner, async (player, use, at) =>
        {
            if (!IsRecombinatorObject(player, use.TargetId))
                return false;

            var world = WorldOf(player);
            if (!await world.WalkUpToStation(use.TargetId, at))
                return true;

            // Sync virtual MagicDust (666,666) and treasury gold both before and after opening the window
            // so the client UI reflects the balances even if the panel resets its display on open.
            var snapshot = InstanceVillage.FullVillageState(BuildVirtualVillageSnapshot(world.Gold));
            await Send(player, snapshot, "0x02c9 virtual MagicDust (666,666) before open");
            await world.OpenWindow(WindowName, InstanceVillage.RecombinatorWindowUi, "0x007b open Anima Sentinel Recombinator");
            await Send(player, snapshot, "0x02c9 virtual MagicDust (666,666) after open");
            return true;
        });

        // Intercept Recombinate C->S (0x028f) when Settlers is removed.
        GameEvents.Packet(InstanceVillage.RecombinateId).Add(owner, async (player, bytes) =>
        {
            return await HandleRecombinateAsync(player, bytes, getSettings(), mod);
        });

        // Intercept Recombinator Ctrl+click quick-move (0x010b).
        GameEvents.Packet(InstanceVillage.RecombinatorQuickMoveId).Add(owner, async (player, bytes) =>
        {
            return await HandleQuickMoveAsync(player, bytes);
        });
    }

    public static void Clear() => StationIds.Clear();

    public static uint ComputeGoldCost(Item left, Item right, double multiplier)
    {
        int avgIlvl = (left.ItemLevel + right.ItemLevel) / 2;
        int totalMods = left.Mods.Count + right.Mods.Count;
        // Smooth gold-only curve scaled by item level & mod count (no Kingsmarch Dust required).
        double baseCost = 10_000.0 + avgIlvl * 600.0 + totalMods * 8_000.0;
        double scaled = baseCost * Math.Clamp(multiplier, 0.0, 10.0);
        return (uint)Math.Clamp(Math.Round(scaled), 0, uint.MaxValue);
    }

    static bool HasCrucibleTree(Item item) =>
        item.ContentData is not null
        && item.ContentData.TryGetValue(CrucibleTreeKey, out string? raw)
        && !string.IsNullOrWhiteSpace(raw);

    static async Task<bool> HandleRecombinateAsync(Player player, byte[] bytes, AnimaSettings settings, IModContext mod)
    {
        InstanceVillage.RecombinateRequest req;
        try { req = InstanceVillage.ReadRecombinate(bytes); }
        catch (InvalidDataException) { return false; }

        var inv = ItemsOf(player);

        var inputs = inv.Items(PlayerInventories.RecombinatorInput);
        var left = inputs.FirstOrDefault(i => i.X == 0);
        var right = inputs.FirstOrDefault(i => i.X == 4) ?? inputs.FirstOrDefault(i => !ReferenceEquals(i, left));
        if (left is null || right is null)
        {
            await Send(player, InstanceVillage.RecombinationChance(0, mode: 0), "0x0293 anima recomb incomplete");
            return true;
        }

        // Sentinel-only: refuse Settlers Predictable (pick-and-choose) mode.
        if (req.PredictableMode)
        {
            if (!req.Execute)
            {
                await Send(player, InstanceVillage.RecombinationChance(0, mode: 0), "0x0293 anima recomb predictable disabled");
                return true;
            }
            await PlayerOf(player).Tell("[Recombinator] Anima League uses Sentinel-era (Unpredictable) recombination only. Deselect mods / switch out of Predictable mode — the right-most item is always kept as the output base.");
            await Send(player, InstanceVillage.RecombinationResult(false, errorOrStatusCode: 3), "0x0291 anima recomb refused (predictable mode disabled)");
            return true;
        }

        // Preview-only request: return 100% chance for Sentinel-style unpredictable combine (always produces an item).
        if (!req.Execute)
        {
            await Send(player, InstanceVillage.RecombinationChance(10_000, mode: 1), "0x0293 anima recomb preview");
            return true;
        }

        // Crucible tree guard: allow 0 or 1 tree, NEVER 2.
        bool leftHasTree = HasCrucibleTree(left.Item);
        bool rightHasTree = HasCrucibleTree(right.Item);
        if (leftHasTree && rightHasTree)
        {
            await PlayerOf(player).Tell("[Recombinator] Cannot combine two items that both have Crucible Passive Skill Trees (only 0 or 1 tree allowed).");
            await Send(player, InstanceVillage.RecombinationResult(false, errorOrStatusCode: 4), "0x0291 anima recomb refused (2 crucible trees)");
            return true;
        }

        uint goldCost = ComputeGoldCost(left.Item, right.Item, settings.RecombinatorGoldMultiplier);
        var world = WorldOf(player);
        if (world.Gold < goldCost)
        {
            await PlayerOf(player).Tell($"[Recombinator] You need {goldCost:N0} gold to recombine these items (you have {world.Gold:N0}).");
            await Send(player, InstanceVillage.RecombinationResult(false, errorOrStatusCode: 5), "0x0291 anima recomb refused (insufficient gold)");
            return true;
        }

        var catalog = ItemsFor(player);
        var rolls = RollsFor(player);
        var output = CombineSentinel(left.Item, right.Item, leftHasTree, rightHasTree, catalog, rolls, Random.Shared);

        if (!inv.TryExchangePair(PlayerInventories.RecombinatorInput, left, right,
                PlayerInventories.RecombinatorOutput, output, out var placedOutput))
        {
            await Send(player, InstanceVillage.RecombinationResult(false, errorOrStatusCode: 1), "0x0291 anima recomb failed");
            return true;
        }

        await world.AddGoldAsync(-(long)goldCost, "Anima Sentinel Recombinator");
        await Send(player, InstanceVillage.FullVillageState(BuildVirtualVillageSnapshot(world.Gold)),
            "0x02c9 refresh treasury gold and virtual MagicDust after recombine");
        await Send(player, InstanceItems.InventoryChange(
            PlayerInventories.InventoryId(PlayerInventories.RecombinatorInput),
            inv.NextRevision(PlayerInventories.RecombinatorInput), [left.Id, right.Id], []),
            "0x00bf anima recomb inputs removed");
        if (placedOutput is not null)
            await Send(player, InstanceItems.InventoryChange(
                PlayerInventories.InventoryId(PlayerInventories.RecombinatorOutput),
                inv.NextRevision(PlayerInventories.RecombinatorOutput), [], [placedOutput]),
                "0x00bf anima recomb output placed");

        await Send(player, InstanceVillage.RecombinationResult(true, 0), "0x0291 anima recomb success");
        await PlayerOf(player).Tell($"[Recombinator] Sentinel combine complete on right-most base for {goldCost:N0} gold.");
        mod.Log($"[anima] {player.Character.Name} recombined items for {goldCost:N0} gold");
        return true;
    }

    static async Task<bool> HandleQuickMoveAsync(Player player, byte[] bytes)
    {
        InstanceVillage.RecombinatorQuickMove move;
        try { move = InstanceVillage.ReadRecombinatorQuickMove(bytes); }
        catch (InvalidDataException) { return false; }

        var inv = ItemsOf(player);
        if (move.IntoRecombinator)
        {
            var src = inv.Remove(PlayerInventories.MainInventory, move.ItemId);
            if (src is null) return true;
            var existing = inv.Items(PlayerInventories.RecombinatorInput);
            int dstX = existing.Any(i => i.X == 0) ? 4 : 0;
            var placed = inv.Put(PlayerInventories.RecombinatorInput, src with { X = (byte)dstX, Y = 0 });
            await Send(player, InstanceItems.InventoryChange(
                PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                inv.NextRevision(PlayerInventories.MainInventory), [src.Id], []),
                "0x00bf anima recomb quick-move out of main");
            await Send(player, InstanceItems.InventoryChange(
                PlayerInventories.InventoryId(PlayerInventories.RecombinatorInput),
                inv.NextRevision(PlayerInventories.RecombinatorInput), [], [placed]),
                "0x00bf anima recomb quick-move into input");
        }
        else
        {
            byte srcRow = move.IsOutputInventory ? PlayerInventories.RecombinatorOutput : PlayerInventories.RecombinatorInput;
            var src = inv.Remove(srcRow, move.ItemId);
            if (src is null) return true;
            var placed = FindFreeRectAndAdd(inv, ItemsFor(player), src.Item);
            if (placed is null)
            {
                // No space in MainInventory: put the item back into its original station slot.
                inv.Put(srcRow, src);
                await PlayerOf(player).Tell("[Recombinator] Not enough inventory space.");
                return true;
            }
            await Send(player, InstanceItems.InventoryChange(
                PlayerInventories.InventoryId(srcRow),
                inv.NextRevision(srcRow), [src.Id], []),
                "0x00bf anima recomb quick-move out of station");
            await Send(player, InstanceItems.InventoryChange(
                PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                inv.NextRevision(PlayerInventories.MainInventory), [], [placed]),
                "0x00bf anima recomb quick-move into main");
        }
        return true;
    }

    static InventoryItem? FindFreeRectAndAdd(PlayerInventories inv, ItemCatalog catalog, Item item)
    {
        var bt = catalog.ByHash(item.TypeHash);
        int needW = Math.Max(1, (int)(bt?.Width ?? 1));
        int needH = Math.Max(1, (int)(bt?.Height ?? 1));
        var existing = inv.Items(PlayerInventories.MainInventory);
        var used = new bool[12, 5];
        foreach (var ex in existing)
        {
            var ebt = catalog.ByHash(ex.Item.TypeHash);
            int w = ebt?.Width ?? 1, h = ebt?.Height ?? 1;
            for (int dx = 0; dx < w; dx++)
                for (int dy = 0; dy < h; dy++)
                    if (ex.X + dx < 12 && ex.Y + dy < 5)
                        used[ex.X + dx, ex.Y + dy] = true;
        }
        for (int x = 0; x <= 12 - needW; x++)
        {
            for (int y = 0; y <= 5 - needH; y++)
            {
                bool fits = true;
                for (int dx = 0; dx < needW && fits; dx++)
                    for (int dy = 0; dy < needH && fits; dy++)
                        if (used[x + dx, y + dy]) fits = false;
                if (fits)
                    return inv.Add(PlayerInventories.MainInventory, (byte)x, (byte)y, item);
            }
        }
        return null;
    }

    /// <summary>
    /// Sentinel 3.18 favorable combine:
    /// - Output base is ALWAYS the right-most item.
    /// - Preserves legacy, lost, influenced, fractured, synthesised mods.
    /// - Allows double-exclusive mods and multimod blocking.
    /// - Keeps the single Crucible tree if either input carried one.
    /// </summary>
    static Item CombineSentinel(
        Item left, Item right, bool leftHasTree, bool rightHasTree, ItemCatalog catalog, ItemRolls rolls, Random rng)
    {
        // Right-most item ALWAYS wins as output base.
        var outputBase = right;

        // Preserve all non-explicit mods from the output base verbatim (Implicit, Enchant, Scourge, Hidden)
        // so inherent implicits like Simplex/Focused Amulets, Heist rings, Synthesis, Corrupted, and Anoints are never lost.
        var preservedNonExplicits = outputBase.Mods
            .Where(m => m.Section != ModSection.Explicit)
            .ToList();

        // Collect only explicit prefixes & suffixes from both items (allowing exclusive/legacy/multimod).
        var prefixes = new List<(ItemMod Mod, bool IsBaseFractured)>();
        var suffixes = new List<(ItemMod Mod, bool IsBaseFractured)>();

        void Bucket(Item src, bool isBase)
        {
            IReadOnlySet<int>? baseFractured = isBase ? src.FracturedIndexes() : null;
            for (int i = 0; i < src.Mods.Count; i++)
            {
                var m = src.Mods[i];
                if (m.Section != ModSection.Explicit) continue;
                var def = catalog.Mods.ByHash(m.Hash);
                bool isBaseFractured = baseFractured?.Contains(i) == true;
                if (def?.GenerationType == 1) prefixes.Add((m, isBaseFractured));
                else if (def?.GenerationType == 2) suffixes.Add((m, isBaseFractured));
            }
        }

        Bucket(left, isBase: false);
        Bucket(right, isBase: true);

        // Respect the output base's affix limits (e.g. Simplex Amulet: 1 prefix / 2 suffixes, Focused Amulet: 0 / 3).
        var (maxPrefixes, maxSuffixes) = rolls.RareMaxAffixes(outputBase);
        var pickedPrefixes = PickSentinelSide(prefixes, maxPrefixes, rng);
        var pickedSuffixes = PickSentinelSide(suffixes, maxSuffixes, rng);

        // Fractured mods only survive from the output base and must lead the explicit section for Item.FracturedIndexes().
        var fracturedKept = new List<ItemMod>();
        var ordinaryExplicits = new List<ItemMod>(pickedPrefixes.Count + pickedSuffixes.Count);
        foreach (var (mod, isBaseFractured) in pickedPrefixes.Concat(pickedSuffixes))
        {
            if (isBaseFractured) fracturedKept.Add(mod);
            else ordinaryExplicits.Add(mod);
        }

        var combinedMods = new List<ItemMod>(preservedNonExplicits.Count + fracturedKept.Count + ordinaryExplicits.Count);
        combinedMods.AddRange(preservedNonExplicits);
        combinedMods.AddRange(fracturedKept);
        combinedMods.AddRange(ordinaryExplicits);

        // Preserve any unique Crucible tree from whichever single item had it.
        var contentData = outputBase.ContentData is not null
            ? new Dictionary<string, string>(outputBase.ContentData, StringComparer.Ordinal)
            : new Dictionary<string, string>(StringComparer.Ordinal);
        if (leftHasTree && !rightHasTree && left.ContentData is not null
            && left.ContentData.TryGetValue(CrucibleTreeKey, out string? tree))
        {
            contentData[CrucibleTreeKey] = tree;
        }

        // Preserve Fractured / Influences / Synthesised properties from both items where applicable.
        var mergedInfluences = (ItemInfluence)((byte)left.Influences | (byte)right.Influences);
        byte outputIlvl = (byte)Math.Clamp((left.ItemLevel + right.ItemLevel) / 2 + 1, 1, 100);

        return outputBase with
        {
            Mods = combinedMods,
            Rarity = ItemRarity.Rare,
            Identified = true,
            FracturedCount = (byte)fracturedKept.Count,
            ItemLevel = outputIlvl,
            Influences = mergedInfluences,
            ContentData = contentData.Count > 0 ? contentData : null,
        };
    }

    static List<(ItemMod Mod, bool IsBaseFractured)> PickSentinelSide(
        List<(ItemMod Mod, bool IsBaseFractured)> pool, int maxAffixes, Random rng)
    {
        if (pool.Count == 0 || maxAffixes <= 0) return [];
        int n = Math.Min(pool.Count, 6);
        var probs = SentinelCountProbs[n];
        double r = rng.NextDouble();
        double acc = 0;
        int targetCount = 1;
        for (int k = 0; k < probs.Length; k++)
        {
            acc += probs[k];
            if (r <= acc) { targetCount = k; break; }
        }
        targetCount = Math.Clamp(targetCount, 0, Math.Min(maxAffixes, pool.Count));

        // Shuffle without dropping exclusive/legacy mods (favorable 3.18 behavior).
        var shuffled = pool.OrderBy(_ => rng.Next()).ToList();
        var chosen = new List<(ItemMod Mod, bool IsBaseFractured)>(targetCount);
        var seenHashes = new HashSet<ushort>();
        foreach (var entry in shuffled)
        {
            if (chosen.Count >= targetCount) break;
            if (seenHashes.Add(entry.Mod.Hash))
                chosen.Add(entry);
        }
        return chosen;
    }
}
