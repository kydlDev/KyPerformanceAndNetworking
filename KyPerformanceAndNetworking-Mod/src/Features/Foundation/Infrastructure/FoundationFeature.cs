// FoundationFeature.cs - What every other feature needs: world start and end, what changed, and the report (FND-01, 04,
// 08).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

/// <summary>
///     What every other feature needs: the start and the end of a world, what changed in it, and the report (FND-01,
///     FND-04, FND-08). It follows Enable Mod only.
/// </summary>
internal sealed class FoundationFeature : IFeature
{
    internal const string FeatureId = "foundation";
    private const string UnitId = "FND-04";
    private const string Lost = "other mods are not detected and no report is written";
    private readonly FeatureGroup _group;

    internal FoundationFeature()
    {
        IPatchPart[] parts =
        {
            new HarmonyPatchPart(UnitId, typeof(WorldOpenedPatch), Lost, "ZNetScene.Awake"),
            new HarmonyPatchPart(UnitId, typeof(WorldClosedPatch), Lost, "ZNet.OnDestroy"),
            new HarmonyPatchPart(UnitId, typeof(WorldTickPatch), Lost, "ZNetScene.Update")
        };
        _group = new FeatureGroup(FeatureId, () => null, Changes.Unit, Changes.Pieces, PhysicsNews.Unit, Picks.Unit,
            FeatureUnits.Make(UnitId, SpareTime.Forget, parts));
        ModLog.Verbose($"FoundationFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("FoundationFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        ModSettings.StepAside.SettingChanged -= FeatureBook.AskAgain;
        ModSettings.StepAside.SettingChanged += FeatureBook.AskAgain;
        return RuleLog.Decision("FoundationFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("FoundationFeature.Stop", _group.Stop());
    }
}
