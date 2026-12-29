// RemainsFeature.cs - Far graves and bodies rest (CRW-08). Off until it is proven.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Remains.Infrastructure;

/// <summary>Far graves and bodies rest (CRW-08). Off until it is proven.</summary>
internal sealed class RemainsFeature : IFeature
{
    internal const string FeatureId = "remains";
    private readonly FeatureGroup _group;

    internal RemainsFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.RestGravesAndBodies, Rest);
        ModLog.Verbose($"RemainsFeature: made, id={Id}");
    }

    /// <summary>CRW-08: has a switch of its own.</summary>
    internal static FeatureUnit Rest { get; } = FeatureUnits.Make("CRW-08", Remains.Forget,
        new ListenerPart("Remains", () => FeatureBook.Listen(Remains.Round),
            () =>
            {
                FeatureBook.Quit(Remains.Round);
                Remains.Forget();
            }),
        new HarmonyPatchPart("CRW-08", typeof(GraveAppearsPatch), "every grave costs as much as a near one",
            "TombStone.Awake"),
        new HarmonyPatchPart("CRW-08", typeof(BodyAppearsPatch), "every body is drawn", "Ragdoll.Start"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("RemainsFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("RemainsFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("RemainsFeature.Stop", _group.Stop());
    }
}
