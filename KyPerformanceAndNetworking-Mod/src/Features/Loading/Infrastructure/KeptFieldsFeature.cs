// KeptFieldsFeature.cs - Things with values of their own are read faster (C09). Off by default.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>Things with values of their own are read faster (C09). Off by default.</summary>
internal sealed class KeptFieldsFeature : IFeature
{
    internal const string FeatureId = "own-fields";
    private readonly FeatureGroup _group;

    internal KeptFieldsFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.FasterOwnFields, Fields);
        ModLog.Verbose($"KeptFieldsFeature: made, id={Id}");
    }

    /// <summary>C09: has a switch of its own.</summary>
    internal static FeatureUnit Fields { get; } = FeatureUnits.Make("C09-fields", OwnFields.Forget,
        new HarmonyPatchPart("C09-fields", typeof(OwnFieldsPatch), "every field of a changed piece is searched",
            "ZNetView.LoadFields"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("KeptFieldsFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("KeptFieldsFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("KeptFieldsFeature.Stop", _group.Stop());
    }
}
