using LocalExile.Client.Sdk;

/// <summary>
/// Minimal LECE client half for Anima League.
/// Anima stays native-UI-first (all gameplay, Harvest 3.13, Cadiro Tattoo shop, Recombinator, and drop rules
/// live on the server, and dedicated Anima bases + 3.13 HarvestCraftOptions rows are delivered declaratively
/// via <c>client-assets/patches/anima.datpatch.json</c>). This entry point confirms the LECE client side is
/// loaded and version-compatible with the server half.
/// </summary>
public sealed class AnimaClientMod : IClientMod
{
    public void Load(IClientContext context)
    {
        context.Logger.Info($"Anima League client half loaded (SDK {context.SdkVersion}; declarative datpatch: patches/anima.datpatch.json).");
    }

    public void Unload() { }
}
