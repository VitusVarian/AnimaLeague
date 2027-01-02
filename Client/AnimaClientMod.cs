using LocalExile.Client.Sdk;

/// <summary>
/// LECE client half for Anima League.
/// Custom Beast Orb stash affinity is paused pending LocalExile-ClientExtender#166 (dynamic mod-currency
/// stash tab view backed by a normal/premium tab).
/// </summary>
public sealed class AnimaClientMod : IClientMod
{
    public void Load(IClientContext context)
    {
        context.Logger.Info(
            $"Anima League client half loaded (SDK {context.SdkVersion}).");
    }

    public void Unload() { }
}
