using GameServer.Core.Protocol.Instance;

/// <summary>
/// Anima League drop matrix &amp; removed-league relocations:
/// - Abyss:               Legacy Phys-taken-as (Anima bases)
/// - Anarchy (Exiles):    Veiled Chaos/Exalted Orbs + Heist alt-bases &amp; Replica uniques
/// - Bestiary (Einhar):   Delve Fossils &amp; Resonators + Legacy Delve mods (Anima bases)
/// - Beyond:              Volatile Vaal Orb (Tainted currencies remain native)
/// - Blight:              Legacy Aura Effect (AMULETS ONLY, Anima amulet base)
/// - Breach:              Catalysts + Legacy Flask mods (Anima flask bases)
/// - Delirium:            Aura Effect Medium Cluster Jewels (current 3.29 notables only)
/// - Incursion:           Catalysts + Settlers Runes + Legacy Incursion mods (Anima bases only)
/// - Legion:              Legacy Shaper/Elder mods (Anima bases)
/// - Ritual:              Hinekora's Lock &amp; Reflecting Mist (also stay in GlobalRare pool)
/// - Wildwood (Morrigan): That Which Was Taken (4 random charm mods)
/// - Shaper/Elder/UE:     Legacy Shaper/Elder mods (Anima bases); Uber Elder -> 5% Legacy 3.10 Shaper's Touch
/// - Sirus/Conquerors:    Legacy Explode Chest &amp; Legacy Tailwind/Elusive (Anima bases)
/// - Maven:               Legacy Elevated/Influenced mods (Anima bases)
/// - Eater/Exarch:        Legacy IIQ gear &amp; Item Quantity Support (handled in MagicFind.cs)
/// </summary>
public static class AnimaDrops
{
    static readonly string[] FossilAndResonatorIds =
    [
        "Metadata/Items/Currency/CurrencyDelveCraftingFire",
        "Metadata/Items/Currency/CurrencyDelveCraftingCold",
        "Metadata/Items/Currency/CurrencyDelveCraftingLightning",
        "Metadata/Items/Currency/CurrencyDelveCraftingPhysical",
        "Metadata/Items/Currency/CurrencyDelveCraftingChaos",
        "Metadata/Items/Currency/CurrencyDelveCraftingLife",
        "Metadata/Items/Currency/CurrencyDelveCraftingDefences",
        "Metadata/Items/Currency/CurrencyDelveCraftingBleedPoison",
        "Metadata/Items/Currency/CurrencyDelveCraftingElemental",
        "Metadata/Items/Currency/CurrencyDelveCraftingCasterMods",
        "Metadata/Items/Currency/CurrencyDelveCraftingAttackMods",
        "Metadata/Items/Currency/CurrencyDelveCraftingMana",
        "Metadata/Items/Currency/CurrencyDelveCraftingSpeed",
        "Metadata/Items/Currency/CurrencyDelveCraftingMinionsAuras",
        "Metadata/Items/Currency/CurrencyDelveCraftingQuality",
        "Metadata/Items/Currency/CurrencyDelveCraftingEnchant",
        "Metadata/Items/Currency/CurrencyDelveCraftingSockets",
        "Metadata/Items/Currency/CurrencyDelveCraftingGemLevel",
        "Metadata/Items/Currency/CurrencyDelveCraftingVaal",
        "Metadata/Items/Currency/CurrencyDelveCraftingAbyss",
        "Metadata/Items/Currency/CurrencyDelveCraftingMirror",
        "Metadata/Items/Currency/CurrencyDelveCraftingCorruptEssence",
        "Metadata/Items/Currency/CurrencyDelveCraftingRandom",
        "Metadata/Items/Currency/CurrencyDelveCraftingLuckyModRolls",
        "Metadata/Items/Currency/CurrencyDelveCraftingSellPrice",
        "Metadata/Items/Delve/DelveSocketableCurrencyReroll1",
        "Metadata/Items/Delve/DelveSocketableCurrencyReroll2",
        "Metadata/Items/Delve/DelveSocketableCurrencyReroll3",
        "Metadata/Items/Delve/DelveSocketableCurrencyReroll4",
    ];

    static readonly string[] CatalystIds =
    [
        "Metadata/Items/Currency/CurrencyJewelleryQualityElemental",
        "Metadata/Items/Currency/CurrencyJewelleryQualityCaster",
        "Metadata/Items/Currency/CurrencyJewelleryQualityAttack",
        "Metadata/Items/Currency/CurrencyJewelleryQualityDefense",
        "Metadata/Items/Currency/CurrencyJewelleryQualityResource",
        "Metadata/Items/Currency/CurrencyJewelleryQualityResistance",
        "Metadata/Items/Currency/CurrencyJewelleryQualityAttribute",
        "Metadata/Items/Currency/CurrencyJewelleryQualityPhysicalChaos",
        "Metadata/Items/Currency/CurrencyJewelleryQualitySpeed",
        "Metadata/Items/Currency/CurrencyJewelleryQualityCritical",
        "Metadata/Items/Currency/CurrencyJewelleryQualityVaal",
        "Metadata/Items/Currency/CurrencyJewelleryQualityPrefix",
        "Metadata/Items/Currency/CurrencyJewelleryQualitySuffix",
    ];

    static readonly string[] SettlersRuneIds =
    [
        "Metadata/Items/Currency/KalguuranRune1",
        "Metadata/Items/Currency/KalguuranRune2",
        "Metadata/Items/Currency/KalguuranRune3",
        "Metadata/Items/Currency/KalguuranRune4",
        "Metadata/Items/Currency/KalguuranRune5",
        "Metadata/Items/Currency/KalguuranRune6",
        "Metadata/Items/Currency/KalguuranRune7",
        "Metadata/Items/Currency/KalguuranRune8",
        "Metadata/Items/Currency/KalguuranRune9",
        "Metadata/Items/Currency/KalguuranRune10",
    ];

    // Verified 3.29.3c legacy / high-tier mod pools attached directly onto Anima bases.
    static readonly string[] ExplodeChestMods =
    [
        "HolyPhysicalExplosionInfluence1",       // Classic 100% 3% phys explode
        "HolyPhysicalExplosionInfluenceMaven_",  // Elevated 100% 5% phys explode + 8-12% phys
    ];

    static readonly string[] TailwindElusiveBootMods =
    [
        "TailwindOnCriticalStrikeInfluence1",
        "TailwindOnCriticalStrikeInfluenceMaven_",
        "ElusiveOnCriticalStrikeInfluence1",
        "ElusiveOnCriticalStrikeInfluenceMaven",
    ];

    static readonly string[] PhysTakenHelmetMods =
    [
        "PhysTakenAsLightningHelmInfluence2",
        "PhysTakenAsLightningHelmInfluenceMaven",
        "PhysTakenAsFireHelmetInfluence2",
        "PhysTakenAsFireHelmetInfluenceMaven",
        "PhysTakenAsColdHelmetInfluence2",
        "PhysTakenAsColdHelmetInfluenceMaven",
        "PhysicalDamageTakenAsFireDelve",
        "PhysicalDamageTakenAsColdDelve",
        "PhysicalDamageTakenAsLightningDelve_",
        "PhysicalDamageTakenAsChaosDelve",
    ];

    static readonly string[] SentinelAuraAmuletMods =
    [
        "RecombinatorSpecialAuraEffect", // 15-20% "of the Sentinel" aura effect (AMULETS ONLY)
    ];

    static readonly string[] IncursionEnhancedMods =
    [
        "IncreasedLifeEnhancedMod",
        "IncreasedLifeEnhancedBodyMod___",
        "IncreasedManaEnhancedModPercent",
        "IncreasedManaEnhancedModReservation",
        "IncreasedEnergyShieldEnhancedModES",
        "AddedFireDamageEnhancedMod",
        "AddedColdDamageEnhancedMod",
        "AddedLightningDamageEnhancedMod",
    ];

    static readonly string[] DelveLegacyMods =
    [
        "DelveHelmetEnemyFireResistanceAura1",
        "PhysicalDamageTakenAsFireDelve",
        "PhysicalDamageTakenAsColdDelve",
        "PhysicalDamageTakenAsLightningDelve_",
        "PhysicalDamageTakenAsChaosDelve",
    ];

    static readonly string[] ShaperElderLegacyMods =
    [
        "AuraEffectInfluence1_",
        "AuraEffectInfluence2",
        "AngerAuraEffectInfluence2",
        "HatredAuraEffectInfluence2__",
        "WrathAuraEffectInfluence2",
        "MalevolenceAuraEffectInfluence2",
        "ZealotryAuraEffectInfluence2_",
    ];

    static readonly string[] MavenElevatedMods =
    [
        "HolyPhysicalExplosionInfluenceMaven_",
        "TailwindOnCriticalStrikeInfluenceMaven_",
        "ElusiveOnCriticalStrikeInfluenceMaven",
        "PhysTakenAsLightningHelmInfluenceMaven",
        "PhysTakenAsFireHelmetInfluenceMaven",
        "PhysTakenAsColdHelmetInfluenceMaven",
    ];

    static readonly string[] FlaskLegacyMods =
    [
        "RecombinatorSpecialMagicUtilityFlaskEffect",
        "FlaskIncreasedDuration1",
    ];

    // Exact 3.10 Shaper's Touch numerator values (all 6 mods are 1-stat at index 0 in 3.29.3c).
    static readonly Dictionary<string, int> LegacyShapersTouchValues = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ManaPerStrengthUnique__1__"] = 2,                  // stock 1 -> 2 mana per 4 str
        ["EnergyShieldPerStrengthUnique__1"] = 2,            // stock 1 -> 2% ES per 10 str
        ["LifePerDexterityUnique__1"] = 2,                   // stock 1 -> 2 life per 4 dex
        ["AccuracyPerIntelligenceUnique__1"] = 4,            // stock 2 -> 4 accuracy per 2 int
        ["EvasionRatingPerIntelligenceUnique__1"] = 2,       // stock 2 -> 2% evasion per 10 int
        ["MeleePhysicalDamagePerDexterityUnique__1_"] = 2,   // stock 2 -> 2% melee phys per 10 dex
    };

    public static void Register(string owner, Func<AnimaSettings> getSettings)
    {
        GameEvents.Drops.Add(owner, drops =>
        {
            string vid = drops.Monster.VarietyId ?? "";
            if (vid.Length == 0) return;

            var settings = getSettings();
            var catalog = ItemsFor(drops.Player);
            var rng = Random.Shared;

            // 1. Uber Elder -> 5% Legacy 3.10 Shaper's Touch (per-drop override so normal drops stay 3.29)
            if (IsUberElder(vid) && RollPct(rng, settings.UberElderLegacyShapersTouchChancePct))
            {
                var shapers = BuildLegacyShapersTouch(drops.Player, rng);
                if (shapers is not null) drops.Made.Add(shapers);
            }

            // 2. Viridian Wildwood: The Black Morrigan (GullGoliath_ only; map Bestiary GullGoliathBestiary_ drops 3-Way Split Orb in BeastOrbs.cs)
            if (string.Equals(vid, BeastOrbs.WildwoodMorriganVarietyId, StringComparison.OrdinalIgnoreCase)
                && RollPct(rng, settings.BlackMorriganTwwtChancePct))
            {
                var twwt = UniquesFor(drops.Player).Create("That Which Was Taken", rng);
                if (twwt is not null) drops.Made.Add(twwt);
            }

            // 3. Beyond -> Volatile Vaal Orb (relocated from Sanctum)
            if (vid.Contains("Beyond", StringComparison.OrdinalIgnoreCase)
                && drops.Monster.Rarity >= GameServer.Core.Protocol.Instance.MonsterRarity.Rare
                && RollPct(rng, settings.BeyondVolatileVaalChancePct))
            {
                AddIfExists(catalog, drops, CraftingOverrides.VolatileVaalOrbId);
            }

            // 4. Anarchy (Rogue Exiles) -> Veiled Chaos/Exalt + Heist Replica uniques
            if (vid.Contains("Exile", StringComparison.OrdinalIgnoreCase))
            {
                if (RollPct(rng, settings.RogueExileVeiledOrbChancePct))
                {
                    string orbId = rng.Next(3) == 0
                        ? CraftingOverrides.VeiledExaltedOrbId
                        : CraftingOverrides.VeiledChaosOrbId;
                    AddIfExists(catalog, drops, orbId);
                }
                if (RollPct(rng, settings.RogueExileHeistReplicaChancePct))
                {
                    var replica = RollRandomReplica(drops.Player, rng);
                    if (replica is not null) drops.Made.Add(replica);
                }
            }

            // 5. Bestiary (Einhar beasts) -> Fossils & Resonators + Legacy Delve Anima bases
            if (vid.Contains("Bestiary", StringComparison.OrdinalIgnoreCase))
            {
                if (RollPct(rng, settings.BestiaryFossilDropChancePct))
                    AddRandomIfExists(catalog, drops, FossilAndResonatorIds, rng);
                if (RollPct(rng, settings.AnimaBaseDropChancePct))
                    TryDropAnimaBase(catalog, drops, "AnimaDelve", "Metadata/Items/Armours/Helmets/HelmetInt11", DelveLegacyMods, rng);
            }

            // 6. Delirium -> Aura Effect Medium Cluster Jewels (current 3.29 notables only)
            if ((vid.Contains("Affliction", StringComparison.OrdinalIgnoreCase)
                || vid.Contains("Delirium", StringComparison.OrdinalIgnoreCase)
                || vid.Contains("Kosis", StringComparison.OrdinalIgnoreCase)
                || vid.Contains("Omniphobia", StringComparison.OrdinalIgnoreCase))
                && RollPct(rng, settings.DeliriumAuraClusterChancePct))
            {
                var cluster = RollAuraMediumCluster(catalog, rng, drops.Monster.Level);
                if (cluster is not null) drops.Made.Add(cluster);
            }

            // 7. Blight -> Legacy Aura Effect (AMULETS ONLY, Anima Marble Amulet base)
            if (vid.Contains("Blight", StringComparison.OrdinalIgnoreCase)
                && drops.Monster.Rarity >= GameServer.Core.Protocol.Instance.MonsterRarity.Rare
                && RollPct(rng, settings.AnimaBaseDropChancePct))
            {
                TryDropAnimaBase(catalog, drops, "AnimaAuraAmulet", "Metadata/Items/Amulet/AmuletAtlas2", SentinelAuraAmuletMods, rng);
            }

            // 8. Abyss -> Legacy Phys-taken-as (Anima Royal Burgonet base)
            if (vid.Contains("Abyss", StringComparison.OrdinalIgnoreCase)
                && drops.Monster.Rarity >= GameServer.Core.Protocol.Instance.MonsterRarity.Rare
                && RollPct(rng, settings.AnimaBaseDropChancePct))
            {
                TryDropAnimaBase(catalog, drops, "AnimaPhysTaken", "Metadata/Items/Armours/Helmets/HelmetStr10", PhysTakenHelmetMods, rng);
            }

            // 9. Breach -> Catalysts + Legacy Flask mods (Anima Quicksilver Flask base)
            if (vid.Contains("Breach", StringComparison.OrdinalIgnoreCase)
                && drops.Monster.Rarity >= GameServer.Core.Protocol.Instance.MonsterRarity.Rare)
            {
                if (RollPct(rng, settings.CatalystDropChancePct))
                    AddRandomIfExists(catalog, drops, CatalystIds, rng);
                if (RollPct(rng, settings.AnimaBaseDropChancePct))
                    TryDropAnimaBase(catalog, drops, "AnimaFlask", "Metadata/Items/Flasks/FlaskUtility6", FlaskLegacyMods, rng);
            }

            // 10. Incursion -> Catalysts + Settlers Runes + Legacy Incursion mods (Anima Sorcerer Gloves base only)
            if (vid.Contains("Incursion", StringComparison.OrdinalIgnoreCase)
                && drops.Monster.Rarity >= GameServer.Core.Protocol.Instance.MonsterRarity.Rare)
            {
                if (RollPct(rng, settings.CatalystDropChancePct))
                    AddRandomIfExists(catalog, drops, CatalystIds, rng);
                if (RollPct(rng, settings.IncursionRuneDropChancePct))
                    AddRandomIfExists(catalog, drops, SettlersRuneIds, rng);
                if (RollPct(rng, settings.AnimaBaseDropChancePct))
                    TryDropAnimaBase(catalog, drops, "AnimaIncursion", "Metadata/Items/Armours/Gloves/GlovesInt9", IncursionEnhancedMods, rng);
            }

            // 11. Legion -> Legacy Shaper/Elder Anima Onyx Amulet bases
            if (vid.Contains("Legion", StringComparison.OrdinalIgnoreCase)
                && drops.Monster.Rarity >= GameServer.Core.Protocol.Instance.MonsterRarity.Rare
                && RollPct(rng, settings.AnimaBaseDropChancePct))
            {
                TryDropAnimaBase(catalog, drops, "AnimaShaperElder", "Metadata/Items/Amulets/Amulet7", ShaperElderLegacyMods, rng);
            }

            // 12. Sirus / Conquerors -> Legacy Explode Chest & Tailwind/Elusive Anima bases
            if (vid.Contains("AtlasExiles/AtlasExile", StringComparison.OrdinalIgnoreCase)
                && RollPct(rng, settings.AnimaBaseDropChancePct * 2.0))
            {
                bool chest = rng.Next(2) == 0;
                TryDropAnimaBase(catalog, drops,
                    chest ? "AnimaExplodeChest" : "AnimaTailwindElusiveBoots",
                    chest ? "Metadata/Items/Armours/BodyArmours/BodyStr15" : "Metadata/Items/Armours/Boots/BootsAtlas1",
                    chest ? ExplodeChestMods : TailwindElusiveBootMods,
                    rng);
            }

            // 13. Shaper / Elder / Uber Elder -> Legacy Shaper/Elder Anima bases
            if (IsShaperOrElder(vid) && RollPct(rng, settings.AnimaBaseDropChancePct * 2.0))
            {
                TryDropAnimaBase(catalog, drops, "AnimaShaperElder", "Metadata/Items/Amulets/Amulet7", ShaperElderLegacyMods, rng);
            }

            // 14. Maven -> Legacy Elevated/Influenced Anima Dragonscale Boots bases
            if ((vid.Contains("MavenBoss/TheMaven", StringComparison.OrdinalIgnoreCase)
                || vid.Contains("MavenBoss/MavenBrainBoss", StringComparison.OrdinalIgnoreCase))
                && RollPct(rng, settings.AnimaBaseDropChancePct * 2.0))
            {
                TryDropAnimaBase(catalog, drops, "AnimaElevated", "Metadata/Items/Armours/Boots/BootsStrDex8", MavenElevatedMods, rng);
            }
        });

        // Also include Incursion/Breach Catalysts & Settlers Runes inside ChestDrops.
        GameEvents.ChestDrops.Add(owner, (player, _, chestType, list) =>
        {
            var settings = getSettings();
            var catalog = ItemsFor(player);
            var rng = Random.Shared;

            if (chestType.Contains("Incursion", StringComparison.OrdinalIgnoreCase))
            {
                if (RollPct(rng, settings.CatalystDropChancePct))
                    TryAddChestCurrency(catalog, list, CatalystIds[rng.Next(CatalystIds.Length)]);
                if (RollPct(rng, settings.IncursionRuneDropChancePct))
                    TryAddChestCurrency(catalog, list, SettlersRuneIds[rng.Next(SettlersRuneIds.Length)]);
            }
            else if (chestType.Contains("Breach", StringComparison.OrdinalIgnoreCase))
            {
                if (RollPct(rng, settings.CatalystDropChancePct))
                    TryAddChestCurrency(catalog, list, CatalystIds[rng.Next(CatalystIds.Length)]);
            }
        });
    }

    static bool RollPct(Random rng, double pct) => pct > 0 && rng.NextDouble() * 100.0 < pct;

    static bool IsUberElder(string varietyId) =>
        varietyId.Contains("TheShaperBossUberElder", StringComparison.OrdinalIgnoreCase)
        || varietyId.Contains("TheElderUber", StringComparison.OrdinalIgnoreCase);

    static bool IsShaperOrElder(string varietyId) =>
        varietyId.Contains("TheShaperBoss", StringComparison.OrdinalIgnoreCase)
        || varietyId.Contains("TheElder/TheElder", StringComparison.OrdinalIgnoreCase);

    static void AddIfExists(ItemCatalog catalog, DropRoll drops, string id)
    {
        if (catalog.ById(id) is not null)
            drops.Items.Add(id);
    }

    static void AddRandomIfExists(ItemCatalog catalog, DropRoll drops, string[] ids, Random rng)
    {
        string id = ids[rng.Next(ids.Length)];
        if (catalog.ById(id) is not null)
            drops.Items.Add(id);
    }

    static void TryAddChestCurrency(ItemCatalog catalog, List<ItemDrops.Drop> list, string id)
    {
        if (catalog.ById(id) is { } type)
            list.Add(new ItemDrops.Drop(ItemCatalog.Create(type) with { StackSize = 1 }, type));
    }

    static void TryDropAnimaBase(
        ItemCatalog catalog, DropRoll drops, string animaModBaseSuffix, string fallbackBaseId,
        string[] legacyModPool, Random rng)
    {
        // TEMP: disabled while upstream PR fixes custom Anima BaseItemType crash during Beast Orb testing.
        return;

        #pragma warning disable CS0162
        // Prefer LECE-appended "Anima <Base>" BaseItemType if present; fall back to stock base with CustomName marker.
        var animaBase = catalog.All.FirstOrDefault(t =>
            t.Id.Contains(animaModBaseSuffix, StringComparison.OrdinalIgnoreCase));
        var chosen = animaBase ?? catalog.ById(fallbackBaseId);
        if (chosen is null) return;

        var item = ItemCatalog.Create(chosen) with
        {
            Rarity = GameServer.Core.Protocol.Instance.ItemRarity.Rare,
            Identified = false,
            ItemLevel = (byte)Math.Clamp(drops.Monster.Level, 81, 100),
            CustomName = animaBase is null ? $"Anima {chosen.Name}" : null,
        };

        // Attach a verified legacy/lost modifier from the source's pool (recombinator fodder).
        var modDef = catalog.Mods.ById(legacyModPool[rng.Next(legacyModPool.Length)]);
        if (modDef is not null)
        {
            int[] values = new int[modDef.Stats.Count];
            for (int i = 0; i < values.Length; i++)
            {
                int min = modDef.Stats[i].Min;
                int max = Math.Max(min, modDef.Stats[i].Max);
                values[i] = rng.Next(min, max + 1);
            }
            item = item with
            {
                Mods = [.. item.Mods, new GameServer.Core.Protocol.Instance.ItemMod(ModSection.Explicit, modDef.Hash, values)],
            };
        }

        drops.Made.Add(item);
    }

    static GameServer.Core.Protocol.Instance.Item? BuildLegacyShapersTouch(Player player, Random rng)
    {
        var def = UniquesFor(player).Find("Shaper's Touch");
        if (def is null) return null;
        var item = UniquesFor(player).Create(def, rng);
        if (item is null) return null;

        var catalog = ItemsFor(player);
        var legacyMods = new List<GameServer.Core.Protocol.Instance.ItemMod>(item.Mods.Count);
        foreach (var m in item.Mods)
        {
            var modDef = catalog.Mods.ByHash(m.Hash);
            if (modDef is not null
                && LegacyShapersTouchValues.TryGetValue(modDef.Id, out int legacyVal)
                && m.Values.Count > 0)
            {
                var updated = m.Values.ToArray();
                updated[0] = legacyVal;
                legacyMods.Add(m with { Values = updated });
            }
            else
            {
                legacyMods.Add(m);
            }
        }

        return item with
        {
            Mods = legacyMods,
            CustomName = "Shaper's Touch (3.10 Legacy)",
        };
    }

    static GameServer.Core.Protocol.Instance.Item? RollRandomReplica(Player player, Random rng)
    {
        var replicas = UniquesFor(player).All
            .Where(u => u.Name.StartsWith("Replica ", StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (replicas.Count == 0) return null;
        return UniquesFor(player).Create(replicas[rng.Next(replicas.Count)], rng);
    }

    static GameServer.Core.Protocol.Instance.Item? RollAuraMediumCluster(
        ItemCatalog catalog, Random rng, int areaLevel)
    {
        var medium = catalog.ById("Metadata/Items/Jewels/JewelPassiveTreeExpansionMedium");
        if (medium is null) return null;

        var item = ItemCatalog.Create(medium) with
        {
            Rarity = GameServer.Core.Protocol.Instance.ItemRarity.Rare,
            Identified = false,
            ItemLevel = (byte)Math.Clamp(areaLevel, 68, 100),
        };

        var auraMod = catalog.Mods.ById("AfflictionJewelSmallPassivesGrantAuraAreaOfEffect3")
            ?? catalog.Mods.ById("AfflictionJewelSmallPassivesGrantAuraAreaOfEffect2")
            ?? catalog.Mods.ById("AfflictionJewelSmallPassivesGrantAuraAreaOfEffect__");

        if (auraMod is not null)
        {
            int[] values = new int[auraMod.Stats.Count];
            for (int i = 0; i < values.Length; i++)
                values[i] = auraMod.Stats[i].Max;
            item = item with
            {
                Mods = [.. item.Mods, new GameServer.Core.Protocol.Instance.ItemMod(ModSection.Explicit, auraMod.Hash, values)],
            };
        }
        return item;
    }
}
