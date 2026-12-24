// FoundationFeature.cs - Holds every performance and networking feature and switches them with the mod (FND-04).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

/// <summary>
///     Holds every performance and networking feature and switches them with the mod (FND-04). A feature that cannot
///     start does not stop the others.
/// </summary>
internal sealed class FoundationFeature : IFeature
{
    internal const string FeatureId = "foundation";
    private readonly IReadOnlyList<FeatureUnit> _units;

    internal FoundationFeature(IReadOnlyList<FeatureUnit> units)
    {
        _units = units;
        ModLog.Verbose($"FoundationFeature: holds {units.Count} feature(s)");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        bool enabled = ModSettings.FeatureOn(null);
        if (RuleLog.IsOn() && ModLog.IsDue("FoundationFeature.IsEnabled", RuleLog.DetailSeconds))
        {
            ModLog.Every("FoundationFeature.IsEnabled", RuleLog.DetailSeconds,
                $"FoundationFeature.IsEnabled: returns {enabled}");
        }

        return enabled;
    }

    /// <summary>Expected outcome: true when no feature is left half way; one that failed is off by itself.</summary>
    public bool Start()
    {
        bool settled = SignalAll(FeatureSignal.SwitchedOn, "started");
        ModLog.Verbose($"FoundationFeature.Start: returns {settled}");
        return settled;
    }

    /// <summary>Expected outcome: true when no feature is left half way.</summary>
    public bool Stop()
    {
        bool settled = SignalAll(FeatureSignal.SwitchedOff, "stopped");
        ModLog.Verbose($"FoundationFeature.Stop: returns {settled}");
        return settled;
    }

    private bool SignalAll(FeatureSignal signal, string now)
    {
        foreach (FeatureUnit unit in _units)
        {
            unit.Signal(signal, null);
        }

        int working = _units.Count(unit => LifecycleRules.IsAttached(unit.State));
        bool settled = _units.All(unit => unit.State != FeatureState.Starting);
        ModLog.State("foundation", signal.ToString(), now, $"{working} of {_units.Count} feature(s) attached");
        return settled;
    }
}
