/// <summary>
/// Strongly typed settings matching <c>settings.json</c>.
/// Reloaded automatically by <see cref="ModHost"/> when <c>settings.json</c> or <c>data/mods/animaleague.json</c> changes.
/// </summary>
public sealed record AnimaSettings(
    double GoldAutoLootRadius = 30.0,
    double CurrencyIirLogCoefficient = 0.834,
    double HarvestCostMultiplier = 1.0,
    double RecombinatorGoldMultiplier = 1.0,
    int VolatileVaalMinPct = 78,
    int VolatileVaalMaxPct = 140,
    int VolatileVaalDestroyPct = 50,
    double ReflectiveMistMinMultiplier = 1.5,
    double ReflectiveMistMaxMultiplier = 2.4,
    double UberElderLegacyShapersTouchChancePct = 5.0,
    double PinnacleIiqGearChancePct = 12.0,
    double PinnacleIiqGemChancePct = 5.0,
    double TattooGoldPriceMultiplier = 1.0,
    double AnimaBaseDropChancePct = 8.0,
    double BlackMorriganTwwtChancePct = 20.0,
    double BeyondVolatileVaalChancePct = 6.0,
    double RogueExileVeiledOrbChancePct = 8.0,
    double RogueExileHeistReplicaChancePct = 6.0,
    double BestiaryFossilDropChancePct = 35.0,
    double DeliriumAuraClusterChancePct = 15.0,
    double IncursionRuneDropChancePct = 25.0,
    double CatalystDropChancePct = 20.0,
    double BeastOrbDropChancePct = 100.0,
    string BeastOrbStashTab = "Beasts"
);
