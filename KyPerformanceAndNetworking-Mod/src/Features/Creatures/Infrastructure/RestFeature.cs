// RestFeature.cs - Animals of a herd that stand still cost less (SIM-06b). Off until it is proven.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Creatures.Infrastructure;

/// <summary>Animals of a herd that stand still cost less (SIM-06b). Off until it is proven.</summary>
internal sealed class RestFeature : IFeature
{
    internal const string FeatureId = "still-animals";
    private readonly FeatureGroup _group;

    internal RestFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.StillAnimalsRest, Still);
        ModLog.Verbose($"RestFeature: made, id={Id}");
    }

    /// <summary>SIM-06b: every fourth step for a body that does not move.</summary>
    internal static FeatureUnit Still { get; } = FeatureUnits.Make("SIM-06b", StillAnimals.Forget,
        new HarmonyPatchPart("SIM-06b", typeof(StillAnimalPatch), "animals that stand still cost as much as others",
            "Character.CustomFixedUpdate"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("RestFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("RestFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("RestFeature.Stop", _group.Stop());
    }
}
