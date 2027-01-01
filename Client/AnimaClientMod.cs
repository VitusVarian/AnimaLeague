using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

/// <summary>
/// LECE client half for Anima League.
/// Registers a Ctrl+Click stash affinity route for Anima's 10 itemized Bestiary Crafting Orbs
/// (<c>Metadata/Items/Currency/Mods/animaleague/BeastOrb*</c>) targeting a normal/quad stash tab named
/// <c>"Beasts"</c>, <c>"Beast Orbs"</c>, <c>"BeastOrbs"</c>, or <c>"Beast Orb"</c> (ignoring case, spaces,
/// and underscores) as a fallback while Fragment Allflame sub-tab routing is tracked in
/// LocalExile-ClientExtender#158.
/// </summary>
public sealed class AnimaClientMod : IClientMod
{
    const string BeastOrbMetadataPrefix = "Metadata/Items/Currency/Mods/animaleague/BeastOrb";
    static readonly HashSet<string> PreferredTabKeys = new(StringComparer.Ordinal)
    {
        "beasts",
        "beastorbs",
        "beastorb",
    };

    static string NormalizeTabName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "";
        var chars = name.Where(c => !char.IsWhiteSpace(c) && c != '_' && c != '-').ToArray();
        return new string(chars).ToLowerInvariant();
    }

    public void Load(IClientContext context)
    {
        int loggedRoutes = 0;

        var route = context.Game.StashAffinity.RegisterRoute(
            "animaleague:beast-orbs",
            ctx =>
            {
                if (ctx.StashKind != StashKind.Personal)
                    return null;
                if (!ctx.Item.MetadataPath.StartsWith(BeastOrbMetadataPrefix, StringComparison.OrdinalIgnoreCase))
                    return null;

                var tabs = context.Game.Inventory.GetStashTabs(StashMode.Personal);
                foreach (var tab in tabs)
                {
                    if (!tab.IsRemoveOnly
                        && tab.Index is >= 0 and <= ushort.MaxValue
                        && PreferredTabKeys.Contains(NormalizeTabName(tab.Name)))
                    {
                        if (loggedRoutes < 5)
                        {
                            loggedRoutes++;
                            context.Logger.Info(
                                $"Beast Orb affinity matched '{ctx.Item.MetadataPath}' -> tab {tab.Index} ('{tab.Name}').");
                        }
                        return new StashAffinityRoute((ushort)tab.Index, ReplaceStockTargets: true);
                    }
                }

                if (loggedRoutes < 5)
                {
                    loggedRoutes++;
                    string available = string.Join(", ", tabs.Select(t => $"{t.Index}:'{t.Name}'"));
                    context.Logger.Info(
                        $"Beast Orb affinity found no matching tab for '{ctx.Item.MetadataPath}' (tabs: [{available}]).");
                }
                return null;
            },
            priority: 10);

        context.TrackDisposable(route);
        context.Logger.Info(
            $"Anima League client half loaded (SDK {context.SdkVersion}; Beast Orb stash affinity registered).");
    }

    public void Unload() { }
}
