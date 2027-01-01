using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

/// <summary>
/// LECE client half for Anima League.
/// Registers a Ctrl+Click stash affinity route for Anima's 10 itemized Bestiary Crafting Orbs
/// (<c>Metadata/Items/Currency/Mods/animaleague/BeastOrb*</c>) targeting a normal/quad stash tab named
/// <c>"Beasts"</c> or <c>"Beast Orbs"</c> (fallback while Fragment Allflame sub-tab routing is unavailable
/// in LECE <c>DatPatchMerger</c> / stock <c>StashTabAffinityId</c>).
/// </summary>
public sealed class AnimaClientMod : IClientMod
{
    const string BeastOrbMetadataPrefix = "Metadata/Items/Currency/Mods/animaleague/BeastOrb";
    static readonly string[] PreferredTabNames = ["Beasts", "Beast Orbs"];

    public void Load(IClientContext context)
    {
        var route = context.Game.StashAffinity.RegisterRoute(
            "animaleague:beast-orbs",
            ctx =>
            {
                if (ctx.StashKind != StashKind.Personal)
                    return null;
                if (!ctx.Item.MetadataPath.StartsWith(BeastOrbMetadataPrefix, StringComparison.OrdinalIgnoreCase))
                    return null;

                var tabs = context.Game.Inventory.GetStashTabs(StashMode.Personal);
                foreach (var targetName in PreferredTabNames)
                {
                    foreach (var tab in tabs)
                    {
                        if (!tab.IsRemoveOnly
                            && tab.Index is >= 0 and <= ushort.MaxValue
                            && string.Equals(tab.Name, targetName, StringComparison.OrdinalIgnoreCase))
                        {
                            return new StashAffinityRoute((ushort)tab.Index, ReplaceStockTargets: true);
                        }
                    }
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
