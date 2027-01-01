using LocalExile.Client.Sdk;

/// <summary>
/// LECE client half for Anima League.
/// Declarative <c>patches/anima.datpatch.json</c> and custom dark-fantasy Beast Orb <c>.dds</c> icons
/// are bundled in <c>client-assets/</c>.
/// Note: <c>IStashAffinityService.RegisterRoute</c> is temporarily disabled because
/// <c>hook_stash_get_affinity_targets_post</c> in LECE <c>phase4_services.cpp</c> crashes PoE 3.29.3c
/// (<c>exe_rva=0x2C8CB02</c>, <c>fault_addr=0x700075</c>) after the <c>0x00e1</c> -&gt; <c>0x00bf</c> move.
/// </summary>
public sealed class AnimaClientMod : IClientMod
{
    public void Load(IClientContext context)
    {
        context.Logger.Info(
            $"Anima League client half loaded (SDK {context.SdkVersion}; Beast Orb stash affinity temporarily disabled).");
    }

    public void Unload() { }
}
