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

        GameEvents.Command(id, "anima", "/anima [command] — show Anima League info or run a mod command", async (conn, args) =>
        {
            var s = GetSettings();
            if (args.Length > 0)
            {
                string sub = args[0].Trim().ToLowerInvariant();
                string[] rest = args.Length > 1 ? args[1..] : [];
                switch (sub)
                {
                    case "help":
                        break;
                    case "ascend":
                        await CampaignSkip.HandleAscendCommandAsync(conn);
                        return;
                    case "tattoos":
                        await CadiroVendor.HandleTattoosCommandAsync(conn, rest, s, mod);
                        return;
                    case "buy_tattoo":
                        await CadiroVendor.HandleBuyTattooCommandAsync(conn, rest, s, mod);
                        return;
                    case "harvest":
                        await Harvest313.HandleHarvestListCommandAsync(conn, s);
                        return;
                    case "harvest_craft":
                        await Harvest313.HandleHarvestCraftCommandAsync(conn, rest, s, mod);
                        return;
                    case "beast_tab":
                        await BeastOrbs.HandleBeastTabCommandAsync(conn, rest, s);
                        return;
                    case "beast_orbs":
                        await BeastOrbs.HandleBeastOrbsCommandAsync(conn, rest, mod);
                        return;
                    case "beast_orb":
                        await BeastOrbs.HandleBeastOrbCommandAsync(conn, rest, mod);
                        return;
                    case "reset_einhar":
                        await BeastOrbs.HandleResetEinharCommandAsync(conn);
                        return;
                    default:
                        await PlayerOf(conn).Tell($"[Anima] Unknown command \"{args[0]}\". Run /anima to list available commands.");
                        return;
                }
            }

            var p = PlayerOf(conn);
            await p.Tell($"[Anima League v{mod.Manifest.Version}]");
            await p.Tell("  /anima ascend — open Ascendancy selector in hideout");
            await p.Tell("  /anima tattoos [search], /anima buy_tattoo <name> — Cadiro Tattoo shop");
            await p.Tell("  /anima harvest, /anima harvest_craft <key> — 3.13 Horticrafting");
            await p.Tell("  /anima beast_tab [name] — Beast Orb stash tab");
            await p.Tell("  /anima beast_orbs [count], /anima beast_orb <key|all> [count] — grant Beast Orbs (test)");
            await p.Tell("  /anima reset_einhar — reset Einhar intro quest flags (test)");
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
