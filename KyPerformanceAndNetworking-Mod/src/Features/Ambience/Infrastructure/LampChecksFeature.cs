// LampChecksFeature.cs - Lamps ask how far away the player is only when he moves (FND-17). Off by default.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Ambience.Infrastructure;

/// <summary>Lamps ask how far away the player is only when he moves (FND-17). Off by default.</summary>
internal sealed class LampChecksFeature : IFeature
{
    internal const string FeatureId = "lamp-checks";
    private readonly FeatureGroup _group;

    internal LampChecksFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.LampsByTravel, Lamps);
        ModLog.Verbose($"LampChecksFeature: made, id={Id}");
    }

    /// <summary>FND-17: has a switch of its own.</summary>
    internal static FeatureUnit Lamps { get; } = FeatureUnits.Make("FND-17", () => { },
        new HarmonyPatchPart("FND-17", typeof(LampChecksPatch), "every lamp asks once a second", "LightLod.OnEnable"),
        new ListenerPart("LampChecks", () => FeatureBook.Listen(LampChecks.Round),
            () =>
            {
                FeatureBook.Quit(LampChecks.Round);
                LampChecks.Forget();
            }));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("LampChecksFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("LampChecksFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("LampChecksFeature.Stop", _group.Stop());
    }
}
