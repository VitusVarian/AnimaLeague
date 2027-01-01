/// <summary>
/// Anima League entry point.
/// Coordinates campaign skip, Magic Finding, Cadiro Tattoo vendor, crafting overrides,
/// Sentinel-style Recombinator bench, Harvest 3.13 recipes, and the full Anima drop matrix.
/// </summary>
public sealed class AnimaMod : IMod, IDisposable
{
    public void Load(IModContext mod)
    {
        string id = mod.Manifest.Id;
        AnimaSettings GetSettings() => mod.Settings<AnimaSettings>();

        CampaignSkip.Register(id, mod);
        MagicFind.Register(id, GetSettings);
        CadiroVendor.Register(id, GetSettings, mod);
        CraftingOverrides.Register(id, GetSettings, mod);
        Recombinator.Register(id, GetSettings, mod);
        Harvest313.Register(id, GetSettings, mod);
        BeastOrbs.Register(id, GetSettings, mod);
        AnimaDrops.Register(id, GetSettings);

        GameEvents.Command(id, "anima", "/anima — show active Anima League rules, tuning settings, and commands", (conn, _) =>
        {
            var s = GetSettings();
            var p = PlayerOf(conn);
            p.Tell($"[Anima League v{mod.Manifest.Version}] Target: LE 0.10.0-beta / PoE 3.29.3c");
            p.Tell($"  • Gold auto-loot: {s.GoldAutoLootRadius:0} cells | IIR->Currency k={s.CurrencyIirLogCoefficient:0.###} (1000% IIR = {MagicFind.PreviewCurrencyPicks(1000, s.CurrencyIirLogCoefficient):0.00}x Divine)");
            p.Tell($"  • Volatile Vaal: {s.VolatileVaalMinPct}%–{s.VolatileVaalMaxPct}% ({s.VolatileVaalDestroyPct}% destroy) | Mist: {s.ReflectiveMistMinMultiplier:0.##}x–{s.ReflectiveMistMaxMultiplier:0.##}x");
            p.Tell($"  • Recombinator: gold-only x{s.RecombinatorGoldMultiplier:0.##} | Cadiro Tattoos: x{s.TattooGoldPriceMultiplier:0.##}");
            p.Tell("  • Commands:");
            p.Tell("    /ascend — open Ascendancy selector in hideout");
            p.Tell("    /tattoos [search], /buy_tattoo <name> — Cadiro Tattoo shop");
            p.Tell("    /anima_harvest, /anima_harvest_craft <key> — 3.13 Horticrafting");
            p.Tell("    /anima_beast_tab [name] — Beast Orb stash tab");
            p.Tell("    /anima_beast_orbs [count], /anima_beast_orb <key|all> [count] — grant Beast Orbs (test)");
            return Task.CompletedTask;
        });

        mod.Log($"[anima] Loaded Anima League v{mod.Manifest.Version} (author: VitusVarian)");
    }

    public void Dispose()
    {
        MagicFind.Unregister();
        CadiroVendor.Clear();
        Recombinator.Clear();
    }
}
