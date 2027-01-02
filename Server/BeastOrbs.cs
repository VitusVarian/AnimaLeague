using GameServer.Core.Protocol.Instance;

/// <summary>
/// Anima League Einhar Bestiary Orb Rework:
/// - Disables the Menagerie &amp; Blood Altar via <see cref="GameEvents.MenagerieDisabled"/> (blocks <c>/menagerie</c>,
///   World-panel pin <c>0x017b</c>, Einhar's <c>OpenMenageriePortal</c> dialogue, and party travel <c>0x0092</c>,
///   and completes <c>bestiary1</c>/<c>bestiary2</c> in-map without visiting the Menagerie or crafting at the
///   Blood Altar).
/// - Suppresses Menagerie storage and Menagerie-full notices via <see cref="GameEvents.BestiaryCapture"/>
///   (<see cref="BestiaryCaptureContext.SuppressMenagerie"/>).
/// - Drops 10 itemized, directly right-click usable Beast Crafting Orbs on the ground at the qualifying red beast's
///   capture location (dedicated stash tab UI paused pending LocalExile-ClientExtender#166).
/// - Distinguishes map Bestiary Black Mórrigan (<c>GullGoliathBestiary_</c>) from Viridian Wildwood The Black Mórrigan
///   (<c>GullGoliath_</c>, which keeps dropping That Which Was Taken in <see cref="AnimaDrops"/>).
/// </summary>
public static class BeastOrbs
{
    public const string Corrupt30QualityId = "Metadata/Items/Currency/Mods/animaleague/BeastOrbCorrupt30Quality";
    public const string RerollSynthId = "Metadata/Items/Currency/Mods/animaleague/BeastOrbRerollSynth";
    public const string AspectCatId = "Metadata/Items/Currency/Mods/animaleague/BeastOrbAspectCat";
    public const string AspectCrabId = "Metadata/Items/Currency/Mods/animaleague/BeastOrbAspectCrab";
    public const string AspectSpiderId = "Metadata/Items/Currency/Mods/animaleague/BeastOrbAspectSpider";
    public const string AspectAvianId = "Metadata/Items/Currency/Mods/animaleague/BeastOrbAspectAvian";
    public const string ImprintMagicId = "Metadata/Items/Currency/Mods/animaleague/BeastOrbImprintMagic";
    public const string SplitThreeWayId = "Metadata/Items/Currency/Mods/animaleague/BeastOrbSplitThreeWay";
    public const string AddMetaModId = "Metadata/Items/Currency/Mods/animaleague/BeastOrbAddMetaMod";
    public const string HinekoraMagicId = "Metadata/Items/Currency/Mods/animaleague/BeastOrbHinekoraMagic";

    public const string MapMorriganVarietyId = "Metadata/Monsters/LeagueAzmeri/GullGoliathBestiary_";
    public const string WildwoodMorriganVarietyId = "Metadata/Monsters/LeagueAzmeri/GullGoliath_";

    const string ImprintTypeId = "Metadata/Items/Currency/CurrencyImprint";
    const string ImprintIdKey = "Bestiary/ImprintId";
    const string MenagerieDisabledMessage =
        "The Menagerie is disabled in Anima League. Capture red beasts in maps to drop itemized Beast Crafting Orbs.";

    sealed record OrbDefinition(string ShortKey, string Id, string Name, string VisualId, ushort VisualHash);

    static readonly OrbDefinition[] OrbDefinitions =
    [
        new("quality", Corrupt30QualityId, "Beast Orb of Ruined Tempering", "Mods/animaleague/BeastOrbCorrupt30Quality", 60000),
        new("synth", RerollSynthId, "Beast Orb of Shifting Synthesis", "Mods/animaleague/BeastOrbRerollSynth", 60001),
        new("cat", AspectCatId, "Beast Orb of the Cat", "Mods/animaleague/BeastOrbAspectCat", 60003),
        new("crab", AspectCrabId, "Beast Orb of the Crab", "Mods/animaleague/BeastOrbAspectCrab", 60004),
        new("spider", AspectSpiderId, "Beast Orb of the Spider", "Mods/animaleague/BeastOrbAspectSpider", 60005),
        new("avian", AspectAvianId, "Beast Orb of the Avian", "Mods/animaleague/BeastOrbAspectAvian", 60006),
        new("imprint", ImprintMagicId, "Beast Orb of Memory", "Mods/animaleague/BeastOrbImprintMagic", 60007),
        new("split", SplitThreeWayId, "Beast Orb of Threefold Division", "Mods/animaleague/BeastOrbSplitThreeWay", 60009),
        new("meta", AddMetaModId, "Beast Orb of Forbidden Craft", "Mods/animaleague/BeastOrbAddMetaMod", 60010),
        new("hinekora", HinekoraMagicId, "Beast Orb of Frost Sight", "Mods/animaleague/BeastOrbHinekoraMagic", 60011),
    ];

    static readonly string[] MetaModIds =
    [
        "StrMasterItemGenerationCannotChangePrefixes",
        "DexMasterItemGenerationCannotChangeSuffixes",
        "IntMasterItemGenerationCannotRollAttackAffixes",
        "StrDexMasterItemGenerationCannotRollCasterAffixes",
        "StrIntMasterItemGenerationCanHaveMultipleCraftedMods",
    ];

    static readonly HashSet<string> ArmourOrWeaponClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Helmet", "Body Armour", "Gloves", "Boots", "Shield",
        "Claw", "Dagger", "Rune Dagger", "Wand", "One Hand Sword", "Thrusting One Hand Sword",
        "One Hand Axe", "One Hand Mace", "Sceptre", "Bow", "Staff", "Warstaff",
        "Two Hand Sword", "Two Hand Axe", "Two Hand Mace", "FishingRod",
    };

    /// <summary>Mapping from verified 3.29.3c <c>MonsterVarieties.Id</c> (normal map red beasts) to Beast Orb item Id.</summary>
    static readonly Dictionary<string, string> BeastToOrb = new(StringComparer.OrdinalIgnoreCase)
    {
        // #1 Craicic Vassal (BestiaryCapturableMonsters row 299)
        ["Metadata/Monsters/LeagueBestiary/ParasiticSquidBestiary"] = Corrupt30QualityId,
        // #2 Vivid Watcher (row 473)
        ["Metadata/Monsters/LeagueHarvest/Green/HarvestSquidT3MemoryLine_"] = RerollSynthId,
        // #3 Farric Tiger Alpha (row 272 — replaces boss-arena Farrul)
        ["Metadata/Monsters/LeagueBestiary/TigerBestiary"] = AspectCatId,
        // #4 Craicic Savage Crab (row 304 — replaces boss-arena Craiceann)
        ["Metadata/Monsters/LeagueBestiary/CrabParasiteLargeBestiary_"] = AspectCrabId,
        // #5 Fenumal Hybrid Arachnid (row 296 — replaces boss-arena Fenumus)
        ["Metadata/Monsters/LeagueBestiary/SpiderPlatedBestiary"] = AspectSpiderId,
        // #6 Saqawine Rhex (row 288 — replaces boss-arena Saqawal)
        ["Metadata/Monsters/LeagueBestiary/Avians/MarakethBirdBestiary"] = AspectAvianId,
        // #7 Craicic Maw / Chimeral frog genus (row 306)
        ["Metadata/Monsters/LeagueBestiary/FrogBestiary"] = ImprintMagicId,
        // #8 Map Bestiary Black Mórrigan (row 479 — distinct from Wildwood GullGoliath_)
        [MapMorriganVarietyId] = SplitThreeWayId,
        // #9 Wild Bristle Matron (row 470)
        ["Metadata/Monsters/LeagueHarvest/Red/HarvestBeastT3MemoryLine_"] = AddMetaModId,
        // #10 Farric Frost Hellion Alpha (row 274)
        ["Metadata/Monsters/LeagueBestiary/HellionBestiary2"] = HinekoraMagicId,
    };

    static readonly Dictionary<string, string> AspectModByOrb = new(StringComparer.Ordinal)
    {
        [AspectCatId] = "GrantsCatAspectCrafted30",
        [AspectCrabId] = "GrantsCrabAspectCrafted30",
        [AspectSpiderId] = "GrantsSpiderAspectCrafted30",
        [AspectAvianId] = "GrantsBirdAspectCrafted30",
    };

    static readonly HashSet<string> AllOrbIds = new(BeastToOrb.Values, StringComparer.Ordinal);

    public static void Register(string owner, Func<AnimaSettings> getSettings, IModContext mod)
    {
        // 0. Register all 10 Beast Orbs in the server ItemCatalog so they exist alongside anima.datpatch.json.
        RegisterItemOverlays(owner, mod);

        // 1. Opt out of the Menagerie & Blood Altar natively via LocalExile's MenagerieDisabled hook.
        //    This blocks World-panel pin (0x017b), /menagerie, Einhar's OpenMenageriePortal dialogue,
        //    and party travel (0x0092), and completes bestiary1 & bestiary2 in-map on the final capture.
        GameEvents.MenagerieDisabled.Add(owner, _ => true);

        // 2. Redirect anyone who was previously parked inside Menagerie_Hub before this league change.
        GameEvents.PlayerEntered.Add(owner, async player =>
        {
            if (string.Equals(player.Layout.Id, WaypointCatalog.MenagerieHub, StringComparison.OrdinalIgnoreCase))
            {
                await PlayerOf(player).Tell(MenagerieDisabledMessage);
                if (AreaTransitionCatalog.HashOf(CampaignSkip.KaruiShoresAreaId) is { } karui)
                {
                    await ChangeArea(player, new PendingTransfer(karui, 0, false, AtSpawn: true)
                    {
                        TransitionType = InstanceTransfer.TransitionWaypoint,
                    }, "Anima Menagerie disabled redirect");
                }
            }
        });

        // 3. Intercept every Bestiary capture: keep it out of the Menagerie store/notices, and drop the
        //    corresponding Beast Crafting Orb at the capture position for our 10 curated red beasts.
        GameEvents.BestiaryCapture.Add(owner, ctx =>
        {
            ctx.SuppressMenagerie = true;

            if (!BeastToOrb.TryGetValue(ctx.VarietyId, out string? orbId)) return;
            var settings = getSettings();
            if (settings.BeastOrbDropChancePct <= 0) return;
            if (settings.BeastOrbDropChancePct < 100.0 && Random.Shared.NextDouble() * 100.0 >= settings.BeastOrbDropChancePct)
                return;

            var player = ctx.Player;
            var at = ctx.Position;
            int copies = Math.Max(1, ctx.Copies);
            _ = DropBeastOrbAsync(player, orbId, at, copies, mod);
        });

        // 4. Right-click currency application for all 10 Beast Orbs.
        GameEvents.CurrencyUse.Add(owner, ctx =>
        {
            var catalog = ItemsFor(ctx.Player);
            var currencyType = catalog.ByHash(ctx.Currency.TypeHash);
            if (currencyType is null || !AllOrbIds.Contains(currencyType.Id))
                return Task.CompletedTask;

            HandleBeastOrbUse(ctx, catalog, currencyType.Id, mod);
            return Task.CompletedTask;
        });

        mod.Log($"[anima] BeastOrbs registered ({BeastToOrb.Count} red beast -> orb mappings; MenagerieDisabled + BestiaryCapture active).");
    }

    static async Task DropBeastOrbAsync(Player player, string orbId, (int X, int Y) at, int copies, IModContext mod)
    {
        try
        {
            var catalog = ItemsFor(player);
            var orbType = catalog.ById(orbId);
            if (orbType is null)
            {
                mod.Log($"[anima] Beast Orb BaseItemType missing in catalog: {orbId}");
                return;
            }

            var orb = ItemCatalog.Create(orbType) with { StackSize = (ushort)Math.Clamp(copies, 1, orbType.MaxStack) };
            await DropAtCell(player, orb, at);
        }
        catch (Exception ex)
        {
            mod.Log($"[anima] failed dropping Beast Orb {orbId}: {ex.Message}");
        }
    }

    static void RegisterItemOverlays(string owner, IModContext mod)
    {
        var template = Items.ById("Metadata/Items/Currency/CurrencyRerollRare");
        if (template is null)
        {
            mod.Log("[anima] WARNING: CurrencyRerollRare template missing; cannot register Beast Orb overlays.");
            return;
        }

        int registered = 0;
        int nextRow = 100_000;
        foreach (var def in OrbDefinitions)
        {
            ItemCatalog.RegisterVisualOverlay(owner, def.VisualId, def.VisualHash);
            var baseType = template with
            {
                Row = nextRow++,
                Id = def.Id,
                Name = def.Name,
                Hash = ItemCatalog.ComputeHash32(def.Id),
                VisualIdentity = def.VisualHash,
                MaxStack = 10,
            };
            ItemCatalog.RegisterOverlay(
                owner,
                baseType,
                new ItemCatalog.BaseTypeOverlayOptions(VisualIdentityId: def.VisualId, CurrencyAction: "reroll"));
            registered++;
        }

        mod.Log($"[anima] Registered {registered} Beast Orb ItemCatalog overlays.");
    }

    public static async Task HandleBeastOrbsCommandAsync(Player conn, string[] args, IModContext mod)
    {
        int count = args.Length > 0 && int.TryParse(args[0], out int parsed) ? Math.Clamp(parsed, 1, 10) : 1;
        await GrantOrbsAsync(conn, OrbDefinitions, count, mod);
    }

    public static async Task HandleBeastOrbCommandAsync(Player conn, string[] args, IModContext mod)
    {
        var player = PlayerOf(conn);
        if (args.Length == 0 || string.IsNullOrWhiteSpace(args[0]))
        {
            string keys = string.Join(", ", OrbDefinitions.Select(d => d.ShortKey));
            await player.Tell($"[Anima] Usage: /anima beast_orb <all|{keys}> [count]");
            return;
        }
        string query = args[0].Trim();
        int count = args.Length > 1 && int.TryParse(args[1], out int parsed) ? Math.Clamp(parsed, 1, 10) : 1;
        if (query.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            await GrantOrbsAsync(conn, OrbDefinitions, count, mod);
            return;
        }
        var matches = OrbDefinitions
            .Where(d => d.ShortKey.Equals(query, StringComparison.OrdinalIgnoreCase)
                || d.ShortKey.Contains(query, StringComparison.OrdinalIgnoreCase)
                || d.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
                || d.Id.Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        if (matches.Length == 0)
        {
            string keys = string.Join(", ", OrbDefinitions.Select(d => d.ShortKey));
            await player.Tell($"[Anima] Unknown Beast Orb \"{query}\". Valid keys: {keys}");
            return;
        }
        await GrantOrbsAsync(conn, matches, count, mod);
    }

    static void HandleBeastOrbUse(CurrencyUseContext ctx, ItemCatalog catalog, string orbId, IModContext mod)
    {
        var target = ctx.Target;
        var baseType = catalog.ByHash(target.TypeHash);
        if (baseType is null)
        {
            ctx.Refusal = "Invalid target item.";
            return;
        }

        switch (orbId)
        {
            case Corrupt30QualityId:
                ApplyCorrupt30Quality(ctx, baseType, target);
                break;
            case RerollSynthId:
                ApplyRerollSynthesis(ctx, catalog, baseType, target);
                break;
            case AspectCatId:
            case AspectCrabId:
            case AspectSpiderId:
            case AspectAvianId:
                ApplyAspect(ctx, catalog, baseType, target, AspectModByOrb[orbId]);
                break;
            case ImprintMagicId:
                ApplyImprintMagic(ctx, catalog, target, mod);
                break;
            case SplitThreeWayId:
                ApplySplitThreeWay(ctx, catalog, target, mod);
                break;
            case AddMetaModId:
                ApplyAddMetaMod(ctx, catalog, target);
                break;
            case HinekoraMagicId:
                ApplyHinekoraMagic(ctx, target);
                break;
        }
    }

    static bool IsLockedByCorruption(Item item, ModCatalog mods) =>
        item.Corrupted || ItemModStats.IsLockedByCorruption(item, mods);

    static int CountAffixes(ModCatalog mods, Item item, int generationType) =>
        item.Mods.Count(m => m.Section == ModSection.Explicit && mods.ByHash(m.Hash)?.GenerationType == generationType);

    // #1 Corrupt Armour/Weapon to 30% Quality
    static void ApplyCorrupt30Quality(CurrencyUseContext ctx, ItemCatalog.BaseType baseType, Item target)
    {
        if (target.Corrupted || target.Mirrored || !ArmourOrWeaponClasses.Contains(baseType.Class))
        {
            ctx.Refusal = "This orb can only be used on an uncorrupted, non-mirrored armour or weapon.";
            return;
        }
        ctx.Result = ItemRolls.ClearForesee(target with { Quality = 30, Corrupted = true });
    }

    // #2 Reroll a Synthesis Implicit on a Synthesised Unique
    static void ApplyRerollSynthesis(CurrencyUseContext ctx, ItemCatalog catalog, ItemCatalog.BaseType baseType, Item target)
    {
        if (target.Rarity != ItemRarity.Unique || !target.Synthesised
            || IsLockedByCorruption(target, catalog.Mods) || target.Mirrored || !target.Identified)
        {
            ctx.Refusal = "Use on an identified, uncorrupted, unmirrored Synthesised unique item.";
            return;
        }

        var pool = UniqueCatalog.SynthesisImplicitsFor(catalog.Mods, baseType.Class, Math.Max(target.ItemLevel, (byte)1));
        var implicits = target.Mods.Select((m, i) => (m, i)).Where(p => p.m.Section == ModSection.Implicit).ToList();
        if (pool.Count == 0 || implicits.Count == 0)
        {
            ctx.Refusal = "This item has no Synthesis implicit to reroll.";
            return;
        }

        var (replaced, at) = implicits[ctx.Random.Next(implicits.Count)];
        var keptStats = new HashSet<uint>();
        foreach (var (other, idx) in implicits)
            if (idx != at && catalog.Mods.ByHash(other.Hash) is { } otherMod)
                foreach (var stat in otherMod.Stats)
                    keptStats.Add(stat.Id);

        var candidates = pool;
        if (keptStats.Count > 0)
        {
            var distinct = candidates.Where(m => !m.Stats.Any(s => keptStats.Contains(s.Id))).ToList();
            if (distinct.Count > 0) candidates = distinct;
        }
        if (candidates.Count > 1)
        {
            var different = candidates.Where(m => m.Hash != replaced.Hash).ToList();
            if (different.Count > 0) candidates = different;
        }

        var chosen = candidates[ctx.Random.Next(candidates.Count)];
        var mods = target.Mods.ToList();
        mods[at] = chosen.Roll(ModSection.Implicit, ctx.Random);
        ctx.Result = ItemRolls.ClearForesee(target with { Mods = mods });
    }

    // #3-#6 Add Level 30 Aspect (Suffix)
    static void ApplyAspect(
        CurrencyUseContext ctx, ItemCatalog catalog, ItemCatalog.BaseType baseType, Item target, string modId)
    {
        var aspectMod = catalog.Mods.ById(modId);
        if (aspectMod is null)
        {
            ctx.Refusal = $"Aspect modifier {modId} is unavailable in game data.";
            return;
        }

        if (target.Rarity == ItemRarity.Unique || IsLockedByCorruption(target, catalog.Mods) || target.Mirrored)
        {
            ctx.Refusal = "Use on a non-unique, uncorrupted, non-mirrored item.";
            return;
        }
        if (!target.Identified)
        {
            ctx.Refusal = "Identify the item first.";
            return;
        }
        if (!BestiaryCrafts.Fits("CraftAspectSkill", baseType.Class))
        {
            ctx.Refusal = "Use on a weapon, armour, or jewellery item.";
            return;
        }

        var rolls = RollsFor(ctx.Player);
        var existingAspects = target.Mods
            .Where(m => catalog.Mods.ByHash(m.Hash)?.Id.Contains("AspectCrafted", StringComparison.Ordinal) == true)
            .ToList();
        var cleaned = target with { Mods = [.. target.Mods.Except(existingAspects)] };
        if (cleaned.Rarity == ItemRarity.Normal)
            cleaned = cleaned with { Rarity = ItemRarity.Magic };

        int maxSuffix = cleaned.Rarity == ItemRarity.Rare ? rolls.RareMaxAffixes(cleaned).Suffix : 1;
        if (CountAffixes(catalog.Mods, cleaned, 2) >= Math.Max(maxSuffix, 1))
        {
            ctx.Refusal = "The item has no open suffix for an Aspect.";
            return;
        }

        ctx.Result = ItemRolls.ClearForesee(cleaned with { Mods = [.. cleaned.Mods, aspectMod.Roll(ModSection.Explicit, ctx.Random)] });
    }

    // #7 Imprint a Magic Item (reuses LocalExile's CurrencyImprint + Bestiary/ImprintId + OriginalItem)
    static void ApplyImprintMagic(CurrencyUseContext ctx, ItemCatalog catalog, Item target, IModContext mod)
    {
        if (target.Rarity != ItemRarity.Magic || IsLockedByCorruption(target, catalog.Mods) || target.Mirrored || !target.Identified)
        {
            ctx.Refusal = "Use on an identified, uncorrupted, unmirrored magic item.";
            return;
        }
        if (target.FracturedCount > 0 || target.Synthesised)
        {
            ctx.Refusal = "Cannot imprint a fractured or synthesised item.";
            return;
        }

        var imprintType = catalog.ById(ImprintTypeId);
        if (imprintType is null)
        {
            ctx.Refusal = "Imprint item base is missing from game data.";
            return;
        }

        string token = target.ContentData?.GetValueOrDefault(ImprintIdKey) is { Length: > 0 } existing
            ? existing
            : Guid.NewGuid().ToString("N");
        var data = target.ContentData is null
            ? new Dictionary<string, string>(StringComparer.Ordinal)
            : new Dictionary<string, string>(target.ContentData, StringComparer.Ordinal);
        data[ImprintIdKey] = token;
        var kept = target with { ContentData = data };
        ctx.Result = kept;

        if (ctx.Preview) return;

        var imprint = ItemCatalog.Create(imprintType) with
        {
            StackSize = 1,
            OriginalItem = ItemRolls.ClearForesee(kept),
            ContentData = new Dictionary<string, string>(StringComparer.Ordinal) { [ImprintIdKey] = token },
        };
        var player = ctx.Player;
        _ = GiveOrDropItemAsync(player, imprint, mod, "Imprint created (placed at feet because your inventory is full).");
    }

    // #8 Split 3-Way (tags all 3 outputs Split; distributes explicit mods round-robin)
    static void ApplySplitThreeWay(CurrencyUseContext ctx, ItemCatalog catalog, Item target, IModContext mod)
    {
        if (target.Rarity == ItemRarity.Unique || IsLockedByCorruption(target, catalog.Mods) || target.Mirrored || target.Split)
        {
            ctx.Refusal = "Use on a non-unique, uncorrupted, non-mirrored, non-split item.";
            return;
        }
        if (!target.Identified)
        {
            ctx.Refusal = "Identify the item first.";
            return;
        }
        if (target.FracturedCount > 0 || target.Synthesised)
        {
            ctx.Refusal = "Cannot split a fractured or synthesised item.";
            return;
        }

        var nonExplicit = target.Mods.Where(m => m.Section != ModSection.Explicit).ToList();
        var explicits = target.Mods.Where(m => m.Section == ModSection.Explicit).ToList();

        // Deterministic shuffle using ctx.Random so Hinekora's Lock previews stay repeatable.
        for (int i = explicits.Count - 1; i > 0; i--)
        {
            int j = ctx.Random.Next(i + 1);
            (explicits[i], explicits[j]) = (explicits[j], explicits[i]);
        }

        var buckets = new List<ItemMod>[3] { [], [], [] };
        for (int i = 0; i < explicits.Count; i++)
            buckets[i % 3].Add(explicits[i]);

        Item BuildSplitPiece(List<ItemMod> pieceExplicits)
        {
            ItemRarity rarity = target.Rarity == ItemRarity.Normal
                ? ItemRarity.Normal
                : pieceExplicits.Count == 0
                    ? ItemRarity.Normal
                    : pieceExplicits.Count <= 2
                        ? ItemRarity.Magic
                        : ItemRarity.Rare;
            return ItemRolls.ClearForesee(target with
            {
                Rarity = rarity,
                Split = true,
                Mods = [.. nonExplicit, .. pieceExplicits],
            });
        }

        ctx.Result = BuildSplitPiece(buckets[0]);
        if (ctx.Preview) return;

        var player = ctx.Player;
        var extra1 = BuildSplitPiece(buckets[1]);
        var extra2 = BuildSplitPiece(buckets[2]);
        _ = GiveOrDropItemAsync(player, extra1, mod, "Split output dropped at feet (inventory full).");
        _ = GiveOrDropItemAsync(player, extra2, mod, "Split output dropped at feet (inventory full).");
    }

    // #9 Add Meta-Mod (Magic or Rare non-unique)
    static void ApplyAddMetaMod(CurrencyUseContext ctx, ItemCatalog catalog, Item target)
    {
        if (target.Rarity is not (ItemRarity.Magic or ItemRarity.Rare)
            || IsLockedByCorruption(target, catalog.Mods) || target.Mirrored || !target.Identified)
        {
            ctx.Refusal = "Use on an identified, uncorrupted, unmirrored magic or rare item.";
            return;
        }

        var rolls = RollsFor(ctx.Player);
        var max = target.Rarity == ItemRarity.Magic ? (Prefix: 1, Suffix: 1) : rolls.RareMaxAffixes(target);
        var choices = MetaModIds
            .Select(catalog.Mods.ById)
            .OfType<ModCatalog.Mod>()
            .Where(m => !target.Mods.Any(x => x.Hash == m.Hash)
                && CountAffixes(catalog.Mods, target, m.GenerationType) < (m.GenerationType == 1 ? max.Prefix : max.Suffix))
            .ToList();

        if (choices.Count == 0)
        {
            ctx.Refusal = "The item has no room for a crafted meta-modifier.";
            return;
        }

        var chosen = choices[ctx.Random.Next(choices.Count)];
        ctx.Result = ItemRolls.ClearForesee(target with { Mods = [.. target.Mods, chosen.Roll(ModSection.Explicit, ctx.Random)] });
    }

    // #10 Hinekora Lock a Magic Item
    static void ApplyHinekoraMagic(CurrencyUseContext ctx, Item target)
    {
        if (target.Rarity != ItemRarity.Magic || target.Corrupted || target.Mirrored || !target.Identified)
        {
            ctx.Refusal = "Use on an identified, uncorrupted, unmirrored magic item.";
            return;
        }

        var rolls = RollsFor(ctx.Player);
        if (rolls.ApplyLock(target, ctx.Random) is not { } locked)
        {
            ctx.Refusal = "This item cannot be locked.";
            return;
        }
        ctx.Result = locked;
    }

    static async Task GrantOrbsAsync(Player player, IReadOnlyList<OrbDefinition> defs, int count, IModContext mod)
    {
        var catalog = ItemsFor(player);
        int granted = 0;
        int missing = 0;
        foreach (var def in defs)
        {
            var orbType = catalog.ById(def.Id);
            if (orbType is null)
            {
                missing++;
                mod.Log($"[anima] /anima_beast_orb missing catalog entry: {def.Id}");
                continue;
            }
            var orb = ItemCatalog.Create(orbType) with { StackSize = (ushort)Math.Clamp(count, 1, orbType.MaxStack) };
            await GiveOrDropItemAsync(player, orb, mod, $"{def.Name} dropped at feet (inventory full).");
            granted++;
        }
        await PlayerOf(player).Tell(
            missing == 0
                ? $"[Anima] Added {granted} Beast Orb stack(s) (x{count})."
                : $"[Anima] Added {granted} Beast Orb stack(s) (x{count}); {missing} missing from catalog.");
    }

    static async Task GiveOrDropItemAsync(Player player, Item item, IModContext mod, string droppedMessage)
    {
        try
        {
            var inv = ItemsOf(player);
            var cell = inv.FreeCell(PlayerInventories.MainInventory, 1, 1, ShapeOf);
            if (cell is { } pos)
            {
                var placed = inv.Add(PlayerInventories.MainInventory, pos.X, pos.Y, item);
                await Send(player, InstanceItems.InventoryChange(
                    PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                    inv.NextRevision(PlayerInventories.MainInventory), [], [placed]),
                    "Beast Orb extra output");
                return;
            }
            var (px, py) = player.Walk.Position(AreaTime(player));
            await DropAtCell(player, item, (px, py));
            await PlayerOf(player).Tell(droppedMessage);
        }
        catch (Exception ex)
        {
            mod.Log($"[anima] failed giving Beast Orb extra output: {ex.Message}");
        }
    }

    static async Task DropAtCell(Player player, Item item, (int X, int Y) cell)
    {
        var groundItem = new WorldItemObject(cell.X, cell.Y, item);
        uint id = player.Instance.Ground.Add(groundItem, player, shared: false);
        await SendGroundItem(player, id, groundItem,
            $"0x02bb create Beast Orb 0x{id:x} at ({cell.X}, {cell.Y})", justDropped: true);
    }
}
