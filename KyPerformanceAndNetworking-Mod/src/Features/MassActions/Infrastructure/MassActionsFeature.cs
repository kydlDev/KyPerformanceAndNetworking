// MassActionsFeature.cs - No freeze when very much happens to objects in one moment (EXT-02).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.MassActions.Infrastructure;

/// <summary>No freeze when very much happens to objects in one moment (EXT-02).</summary>
internal sealed class MassActionsFeature : IFeature
{
    internal const string FeatureId = "mass-actions";
    private readonly FeatureGroup _group;

    internal MassActionsFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.SmootherMassActions, Turns);
        ModLog.Verbose($"MassActionsFeature: made, id={Id}");
    }

    /// <summary>EXT-02: what does not fit into a frame waits for the next ones.</summary>
    internal static FeatureUnit Turns { get; } = FeatureUnits.Make("EXT-02", MassActions.Finish,
        new ListenerPart("MassActions", () => FeatureBook.Ticked += MassActions.Round,
            () => FeatureBook.Ticked -= MassActions.Round),
        new HarmonyPatchPart("EXT-02", typeof(ObjectMessagePatch), "the game freezes when a mod breaks very much at " +
                                                                   "once",
            "ZNetView.HandleRoutedRPC"),
        new HarmonyPatchPart("EXT-02", typeof(SceneClosesPatch), "the last of many actions before a logout can be lost",
            "ZNetScene.Shutdown"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("MassActionsFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("MassActionsFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("MassActionsFeature.Stop", _group.Stop());
    }
}
