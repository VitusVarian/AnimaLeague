using GameServer.Core.Protocol.Instance;

/// <summary>
/// Magic Finding &amp; global quality-of-life rules for Anima League:
/// - Gold auto-loot pickup radius doubled (default 30 cells, configurable via settings.json)
/// - Logarithmic IIR -> Currency TierPicks scaling (1000% IIR -> ~3.0x Divine Orb chance at k = 0.834)
/// - Eater of Worlds &amp; Searing Exarch exclusive legacy IIQ rare gear and Item Quantity Support gem drops
/// </summary>
public static class MagicFind
{
    public const string ItemQuantitySupportId = "Metadata/Items/Gems/SupportGemItemQuantity";

    static readonly string[] EaterExarchBossIds =
    [
        "Metadata/Monsters/AtlasInvaders/CleansingMonsters/CleansingBoss", // The Searing Exarch
        "Metadata/Monsters/AtlasInvaders/ConsumeMonsters/ConsumeBoss",     // The Eater of Worlds
    ];

    static readonly string[] LegacyIiqModIds =
    [
        "ItemFoundQuantityIncrease4",     // 17–20% (of Amassment)
        "ItemFoundQuantityIncrease3",     // 13–16% (of Hoarding)
        "ItemFoundQuantityIncrease2",     // 9–12%  (of Gathering)
        "ItemFoundQuantityIncrease1",     // 4–8%   (of Collecting)
        "ItemFoundQuantityIncreaseUber2", // 8–10%  (Shaper/Elder)
        "ItemFoundQuantityIncreaseUber1", // 4–7%   (Shaper/Elder)
    ];

    static Func<ItemDrops.TieredPick, double, double>? _installedHook;
    static Func<ItemDrops.TieredPick, double, double>? _previousHook;

    public static void Register(string owner, Func<AnimaSettings> getSettings)
    {
        // Doubled gold pickup radius (stock default is 15).
        GameHooks.GoldAutoLootRadius.Add(owner, (_, _) => getSettings().GoldAutoLootRadius);

        // Logarithmic diminishing-returns IIR scaling for currency drops.
        // Note: ItemDrops.TierPicksHook is single-holder across the Gateway; save/restore on unload.
        _previousHook = ItemDrops.TierPicksHook;
        _installedHook = (pick, rarityFactor) =>
        {
            if (pick != ItemDrops.TieredPick.Currency || rarityFactor <= 1.0)
                return _previousHook?.Invoke(pick, rarityFactor) ?? 1.0;

            double k = getSettings().CurrencyIirLogCoefficient;
            double picks = 1.0 + k * Math.Log(rarityFactor);
            return Math.Max(1.0, picks);
        };
        ItemDrops.TierPicksHook = _installedHook;

        // Eater of Worlds & Searing Exarch exclusive legacy IIQ gear & Item Quantity Support gem drops.
        GameEvents.Drops.Add(owner, drops =>
        {
            if (!IsEaterOrExarch(drops.Monster.VarietyId))
                return;

            var settings = getSettings();
            var player = drops.Player;
            var catalog = ItemsFor(player);
            var rng = Random.Shared;

            if (settings.PinnacleIiqGemChancePct > 0 && rng.NextDouble() * 100.0 < settings.PinnacleIiqGemChancePct)
            {
                if (catalog.ById(ItemQuantitySupportId) is not null)
                    drops.Items.Add(ItemQuantitySupportId);
            }

            if (settings.PinnacleIiqGearChancePct > 0 && rng.NextDouble() * 100.0 < settings.PinnacleIiqGearChancePct)
            {
                var iiqItem = RollLegacyIiqRare(catalog, rng, drops.Monster.Level);
                if (iiqItem is not null)
                    drops.Made.Add(iiqItem);
            }
        });
    }

    public static void Unregister()
    {
        if (ReferenceEquals(ItemDrops.TierPicksHook, _installedHook))
            ItemDrops.TierPicksHook = _previousHook;
        _installedHook = null;
        _previousHook = null;
    }

    public static double PreviewCurrencyPicks(double iirPct, double k)
    {
        if (iirPct <= 0 || k <= 0) return 1.0;
        double rarityFactor = 1.0 + iirPct / 100.0;
        return Math.Max(1.0, 1.0 + k * Math.Log(rarityFactor));
    }

    static bool IsEaterOrExarch(string? varietyId)
    {
        if (string.IsNullOrEmpty(varietyId)) return false;
        foreach (string id in EaterExarchBossIds)
            if (varietyId.Contains(id, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    static GameServer.Core.Protocol.Instance.Item? RollLegacyIiqRare(
        ItemCatalog catalog, Random rng, int areaLevel)
    {
        // Legacy IIQ rare gear prefers jewellery/gloves/boots (classic MF slots).
        string[] candidateIds =
        [
            "Metadata/Items/Amulet/AmuletAtlas2",        // Marble Amulet (singular Amulet/)
            "Metadata/Items/Amulets/Amulet7",            // Onyx Amulet
            "Metadata/Items/Rings/Ring1",                // Iron Ring
            "Metadata/Items/Armours/Gloves/GlovesDex1",  // Rawhide Gloves
            "Metadata/Items/Armours/Boots/BootsDex1",    // Rawhide Boots
        ];

        string chosenId = candidateIds[rng.Next(candidateIds.Length)];
        var baseType = catalog.ById(chosenId);
        if (baseType is null) return null;

        // Roll a verified non-unique legacy Item Quantity explicit suffix.
        string chosenModId = LegacyIiqModIds[rng.Next(LegacyIiqModIds.Length)];
        var iiqMod = catalog.Mods.ById(chosenModId)
            ?? catalog.Mods.All.FirstOrDefault(m =>
                LegacyIiqModIds.Contains(m.Id, StringComparer.OrdinalIgnoreCase));

        var item = ItemCatalog.Create(baseType) with
        {
            Rarity = GameServer.Core.Protocol.Instance.ItemRarity.Rare,
            Identified = false,
            ItemLevel = (byte)Math.Clamp(areaLevel, 81, 100),
            CustomName = "Anima Relic",
        };

        if (iiqMod is not null)
        {
            int[] values = new int[iiqMod.Stats.Count];
            for (int i = 0; i < values.Length; i++)
            {
                int min = iiqMod.Stats[i].Min;
                int max = Math.Max(min, iiqMod.Stats[i].Max);
                values[i] = rng.Next(min, max + 1);
            }
            item = item with
            {
                Mods = [.. item.Mods, new GameServer.Core.Protocol.Instance.ItemMod(ModSection.Explicit, iiqMod.Hash, values)],
            };
        }

        return item;
    }
}
