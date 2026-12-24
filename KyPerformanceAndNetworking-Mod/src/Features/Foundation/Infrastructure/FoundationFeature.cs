// FoundationFeature.cs - What every other feature needs: the start and the end of a world and the report (FND-04, 08).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

/// <summary>
///     What every other feature needs: the start and the end of a world and the report (FND-04, FND-08). It follows
///     Enable Mod only.
/// </summary>
internal sealed class FoundationFeature : IFeature
{
    internal const string FeatureId = "foundation";
    private readonly FeatureGroup _group;
    private const string Lost = "other mods are not detected and no report is written";

    internal FoundationFeature()
    {
        _group = new FeatureGroup(FeatureId, () => null, FeatureUnits.Make("FND-04", Forget, new HarmonyPatchPart("FN" +
            "D-04", typeof(WorldOpenedPatch), Lost, "ZNetScene.Awake"), new HarmonyPatchPart("FND-0" +
                "4", typeof(WorldClosedPatch), Lost, "ZNet.OnDestroy"), new HarmonyPatchPart("FND-0" +
                    "4", typeof(WorldTickPatch), Lost, "ZNetScene.Update")));
        ModLog.Verbose($"FoundationFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled() => _group.IsEnabled();

    public bool Start() => _group.Start();

    public bool Stop() => _group.Stop();

    private static void Forget()
    {
        ModLog.Verbose($"FoundationFeature.Forget: nothing to forget, in world={FeatureBook.InWorld}");
    }
}
