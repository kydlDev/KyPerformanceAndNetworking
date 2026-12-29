// FarViewFeature.cs - Trees and buildings beyond the land that the game makes (REN-18). Off until it is proven.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.FarView.Infrastructure;

/// <summary>Trees and buildings beyond the land that the game makes (REN-18). Off until it is proven.</summary>
internal sealed class FarViewFeature : IFeature
{
    internal const string FeatureId = "far-view";
    private readonly FeatureGroup _group;

    internal FarViewFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.FarTreesAndBuildings, Far);
        ModLog.Verbose($"FarViewFeature: made, id={Id}");
    }

    /// <summary>REN-18: has a switch of its own.</summary>
    internal static FeatureUnit Far { get; } = FeatureUnits.Make("REN-18", FarView.Forget,
        new ListenerPart("FarView", () => FeatureBook.Listen(FarView.Round),
            () =>
            {
                FeatureBook.Quit(FarView.Round);
                FarView.Forget();
            }));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("FarViewFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("FarViewFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("FarViewFeature.Stop", _group.Stop());
    }
}
