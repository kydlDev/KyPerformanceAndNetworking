// CrowdedFiresFeature.cs - Many fires together shine weaker (REN-40). Off until its look is approved.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Many fires together shine weaker (REN-40). Off until its look is approved.</summary>
internal sealed class CrowdedFiresFeature : IFeature
{
    internal const string FeatureId = "many-fires";
    private readonly FeatureGroup _group;

    internal CrowdedFiresFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.SoftenManyFires, Fires);
        ModLog.Verbose($"CrowdedFiresFeature: made, id={Id}");
    }

    /// <summary>REN-40: light, glow, flames and shadows of many fires.</summary>
    internal static FeatureUnit Fires { get; } = FeatureUnits.Make("REN-40", CrowdedFires.Forget,
        new ListenerPart("CrowdedFires", () => FeatureBook.Listen(CrowdedFires.Round),
            () => FeatureBook.Quit(CrowdedFires.Round)));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("CrowdedFiresFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("CrowdedFiresFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("CrowdedFiresFeature.Stop", _group.Stop());
    }
}
