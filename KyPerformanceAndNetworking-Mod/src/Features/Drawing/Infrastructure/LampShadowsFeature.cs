// LampShadowsFeature.cs - Only the nearest lamps throw shadows of small things (REN-39). Off until it is proven.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Only the nearest lamps throw shadows of small things (REN-39). Off until it is proven.</summary>
internal sealed class LampShadowsFeature : IFeature
{
    internal const string FeatureId = "lamp-shadows";
    private readonly FeatureGroup _group;

    internal LampShadowsFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.FewerSmallLampShadows, Lamps);
        ModLog.Verbose($"LampShadowsFeature: made, id={Id}");
    }

    /// <summary>REN-39: has a switch of its own.</summary>
    internal static FeatureUnit Lamps { get; } = FeatureUnits.Make("REN-39", LampShadows.Forget,
        new ListenerPart("LampShadows", () => FeatureBook.Listen(LampShadows.Round),
            () =>
            {
                FeatureBook.Quit(LampShadows.Round);
                LampShadows.Forget();
            }));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("LampShadowsFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("LampShadowsFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("LampShadowsFeature.Stop", _group.Stop());
    }
}
