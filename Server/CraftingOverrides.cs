using GameServer.Core.Protocol.Instance;

/// <summary>
/// Crafting overrides for Anima League:
/// 1. Volatile Vaal Orb (CurrencyHellscapeModValues): uniques only, same destroy chance (default 50%),
///    explicit multiplier widened to 78%–140% (stock 3.29 is 78%–122%).
/// 2. Reflecting Mist (ReflectiveMist): multiplier widened to 1.5x–2.4x (stock 3.29 is ~1.5x–2.1x).
/// 3. Hinekora's Lock foresee support: deterministic preview for Volatile Vaal Orb, Reflecting Mist,
///    and Locus of Corruption (TempleCorrupt) using the target item's lock seed.
/// 4. Veiled Chaos Orb &amp; Veiled Exalted Orb: right-click usable without Jun/Betrayal, rolling veiled/crafted-tier
///    unveilable mods directly.
/// </summary>
public static class CraftingOverrides
{
    public const string VolatileVaalOrbId = VaalCorruption.VolatileOrb;
    public const string ReflectingMistId = CurrencyEffects.ReflectingMist;
    public const string HinekorasLockId = CurrencyEffects.HinekorasLock;
    public const string VeiledChaosOrbId = "Metadata/Items/Currency/CurrencyRerollRareVeiledChaos";
    public const string VeiledExaltedOrbId = "Metadata/Items/Currency/CurrencyRerollRareVeiled";

    public static void Register(string owner, Func<AnimaSettings> getSettings, IModContext mod)
    {
        GameEvents.CurrencyUse.Add(owner, ctx =>
        {
            var catalog = ItemsFor(ctx.Player);
            var currencyType = catalog.ByHash(ctx.Currency.TypeHash);
            if (currencyType is null) return Task.CompletedTask;

            var settings = getSettings();

            // 1. Volatile Vaal Orb (78%–140%, uniques only, 50% destroy, supports Hinekora's Lock preview).
            if (currencyType.Id == VolatileVaalOrbId)
            {
                HandleVolatileVaal(ctx, catalog, settings);
                return Task.CompletedTask;
            }

            // 2. Reflecting Mist (1.5x–2.4x on rare rings & amulets, supports Hinekora's Lock preview).
            if (currencyType.Id == ReflectingMistId)
            {
                HandleReflectingMist(ctx, catalog, settings);
                return Task.CompletedTask;
            }

            // 3. Locus of Corruption (TempleCorrupt) Hinekora's Lock preview pass-through.
            if (currencyType.Id == VaalCorruption.TempleCorrupt && ctx.Preview)
            {
                HandleLocusPreview(ctx, catalog);
                return Task.CompletedTask;
            }

            // 4. Veiled Chaos / Veiled Exalt without Jun (right-click rolls directly).
            if (currencyType.Id is VeiledChaosOrbId or VeiledExaltedOrbId)
            {
                HandleVeiledOrb(ctx, catalog, currencyType.Id, mod);
                return Task.CompletedTask;
            }

            return Task.CompletedTask;
        });
    }

    static void HandleVolatileVaal(CurrencyUseContext ctx, ItemCatalog catalog, AnimaSettings settings)
    {
        var target = ctx.Target;
        if (target.Rarity != ItemRarity.Unique || target.Corrupted || target.Mirrored)
        {
            ctx.Refusal = "Volatile Vaal Orb can only be used on uncorrupted, non-mirrored unique items.";
            return;
        }

        var rng = ctx.Random;
        int minPct = Math.Clamp(settings.VolatileVaalMinPct, 1, 300);
        int maxPct = Math.Clamp(settings.VolatileVaalMaxPct, minPct, 300);
        int destroyPct = Math.Clamp(settings.VolatileVaalDestroyPct, 0, 100);

        // Hinekora's Lock preview uses ctx.Random deterministically without destroying the real item.
        if (rng.Next(100) < destroyPct)
        {
            if (ctx.Preview)
            {
                ctx.Result = target with { CustomName = "[FORESEE: DESTROYED]" };
                return;
            }
            ctx.Result = VaalCorruption.Destroyed;
            return;
        }

        int percent = rng.Next(minPct, maxPct + 1);
        var updatedMods = new List<ItemMod>(target.Mods.Count);
        foreach (var m in target.Mods)
        {
            if (m.Values.Count == 0)
            {
                updatedMods.Add(m);
                continue;
            }
            var scaled = new int[m.Values.Count];
            for (int i = 0; i < scaled.Length; i++)
                scaled[i] = (int)Math.Round(m.Values[i] * (percent / 100.0), MidpointRounding.AwayFromZero);
            updatedMods.Add(m with { Values = scaled });
        }

        ctx.Result = target with
        {
            Mods = updatedMods,
            Corrupted = true,
        };
    }

    static void HandleReflectingMist(CurrencyUseContext ctx, ItemCatalog catalog, AnimaSettings settings)
    {
        var target = ctx.Target;
        var baseType = catalog.ByHash(target.TypeHash);
        if (baseType is null || target.Rarity != ItemRarity.Rare || target.Corrupted || target.Mirrored
            || baseType.Class is not ("Ring" or "Amulet"))
        {
            ctx.Refusal = "Reflecting Mist can only be used on uncorrupted rare rings or amulets.";
            return;
        }

        double minMult = Math.Clamp(settings.ReflectiveMistMinMultiplier, 1.0, 5.0);
        double maxMult = Math.Clamp(settings.ReflectiveMistMaxMultiplier, minMult, 5.0);
        var rng = ctx.Random;
        double mult = minMult + rng.NextDouble() * (maxMult - minMult);

        var updatedMods = new List<ItemMod>(target.Mods.Count);
        foreach (var m in target.Mods)
        {
            if (m.Values.Count == 0)
            {
                updatedMods.Add(m);
                continue;
            }
            bool positive = rng.Next(2) == 0;
            double factor = positive ? mult : -mult;
            var scaled = new int[m.Values.Count];
            for (int i = 0; i < scaled.Length; i++)
                scaled[i] = (int)Math.Round(m.Values[i] * factor, MidpointRounding.AwayFromZero);
            updatedMods.Add(m with { Values = scaled });
        }

        ctx.Result = target with
        {
            Mods = updatedMods,
            Mirrored = !ctx.Preview,
        };
    }

    static void HandleLocusPreview(CurrencyUseContext ctx, ItemCatalog catalog)
    {
        var target = ctx.Target;
        if (target.Corrupted || target.Mirrored) return;
        // Simulate Locus of Corruption outcome deterministically under Hinekora's Lock's RNG stream:
        // 25% Poof, 25% Double Implicit, 25% Brick to Rare, 25% All White Sockets.
        int roll = ctx.Random.Next(4);
        ctx.Result = roll switch
        {
            0 => target with { CustomName = "[FORESEE: POOF]" },
            1 => target with { Corrupted = true, CustomName = "[FORESEE: DOUBLE IMPLICIT]" },
            2 => target with { Corrupted = true, Rarity = ItemRarity.Rare, CustomName = "[FORESEE: BRICK]" },
            _ => target with
            {
                Corrupted = true,
                Sockets = target.Sockets.Select(s => s with { Colour = SocketColour.White }).ToArray(),
                CustomName = "[FORESEE: ALL WHITE]",
            },
        };
    }

    static void HandleVeiledOrb(CurrencyUseContext ctx, ItemCatalog catalog, string currencyId, IModContext mod)
    {
        var target = ctx.Target;
        if (target.Rarity != ItemRarity.Rare || target.Corrupted || target.Mirrored)
        {
            ctx.Refusal = "Veiled Orbs can only be used on uncorrupted, non-mirrored rare items.";
            return;
        }

        var baseType = catalog.ByHash(target.TypeHash);
        if (baseType is null) return;

        bool isChaos = currencyId == VeiledChaosOrbId;
        var rng = ctx.Random;

        // Collect eligible unveiling-style modifiers (preferring Veiled/Chosen mods in catalog).
        var veiledPool = catalog.Mods.All
            .Where(m => m.Id.Contains("Veiled", StringComparison.OrdinalIgnoreCase)
                || m.Id.Contains("Chosen", StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (veiledPool.Count == 0)
        {
            mod.Log("[anima] no veiled modifiers found in catalog; Veiled Orb refused");
            ctx.Refusal = "No eligible veiled modifiers available for this item.";
            return;
        }

        var chosen = veiledPool[rng.Next(veiledPool.Count)];
        int[] values = new int[chosen.Stats.Count];
        for (int i = 0; i < values.Length; i++)
        {
            int min = chosen.Stats[i].Min;
            int max = Math.Max(min, chosen.Stats[i].Max);
            values[i] = rng.Next(min, max + 1);
        }
        var veiledMod = new ItemMod(ModSection.Explicit, chosen.Hash, values);

        var currentMods = target.Mods.ToList();
        if (isChaos)
        {
            // Keep locked prefixes/suffixes if metamods exist (Prefixes/Suffixes Cannot Be Changed).
            bool keepPrefixes = currentMods.Any(m => catalog.Mods.ByHash(m.Hash)?.Id.Contains("PrefixesCannotBeChanged", StringComparison.OrdinalIgnoreCase) == true);
            bool keepSuffixes = currentMods.Any(m => catalog.Mods.ByHash(m.Hash)?.Id.Contains("SuffixesCannotBeChanged", StringComparison.OrdinalIgnoreCase) == true);
            currentMods.RemoveAll(m =>
            {
                var def = catalog.Mods.ByHash(m.Hash);
                if (def is null) return false;
                if (keepPrefixes && def.GenerationType == 1) return false;
                if (keepSuffixes && def.GenerationType == 2) return false;
                return def.GenerationType is 1 or 2;
            });
            currentMods.Add(veiledMod);
        }
        else
        {
            // Veiled Exalted Orb: removes one non-protected modifier and adds a veiled modifier directly (no Jun needed).
            var removable = currentMods
                .Where(m =>
                {
                    var def = catalog.Mods.ByHash(m.Hash);
                    return def is not null && def.GenerationType is 1 or 2;
                })
                .ToList();
            if (removable.Count > 0)
                currentMods.Remove(removable[rng.Next(removable.Count)]);
            currentMods.Add(veiledMod);
        }

        ctx.Result = target with
        {
            Mods = currentMods,
            Identified = true,
        };
    }
}
