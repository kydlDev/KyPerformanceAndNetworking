// SlowCausesFeature.cs - The log says what makes slow frames, with a switch of its own (OWN-10). Off by default.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.SlowFrames.Infrastructure;

/// <summary>The log says what makes slow frames, with a switch of its own (OWN-10). Off by default.</summary>
internal sealed class SlowCausesFeature : IFeature
{
    internal const string FeatureId = "slow-causes";
    private readonly FeatureGroup _group;

    internal SlowCausesFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.NameSlowCauses, Causes);
        ModLog.Verbose($"SlowCausesFeature: made, id={Id}");
    }

    /// <summary>OWN-10: which mod, or what else, made a slow frame.</summary>
    internal static FeatureUnit Causes { get; } = FeatureUnits.Make("OWN-10b", SlowCauses.Forget,
        new ForeignTimesPart(),
        new ListenerPart("SlowCauses", () => FeatureBook.Ticked += SlowCauses.Round,
            () => FeatureBook.Ticked -= SlowCauses.Round));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("SlowCausesFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("SlowCausesFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("SlowCausesFeature.Stop", _group.Stop());
    }
}
