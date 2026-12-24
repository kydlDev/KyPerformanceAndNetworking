// FeatureGroup.cs - One switch in the settings for a group of features (FND-04, FND-11).

using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using KydlCore.Common;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

/// <summary>
///     One switch in the settings for a group of features (FND-04, FND-11). A feature that cannot start does not stop
///     the others of its group.
/// </summary>
internal sealed class FeatureGroup
{
    private readonly Func<ConfigEntry<bool>> _switch;
    private readonly IReadOnlyList<FeatureUnit> _units;

    /// <param name="id">The id of the group.</param>
    /// <param name="ownSwitch">The group's setting; its answer is null for a group without one.</param>
    /// <param name="units">The features of the group.</param>
    internal FeatureGroup(string id, Func<ConfigEntry<bool>> ownSwitch, params FeatureUnit[] units)
    {
        Id = id;
        _switch = ownSwitch;
        _units = units;
        foreach (FeatureUnit unit in units)
        {
            FeatureBook.Add(unit);
        }

        ModLog.Verbose($"FeatureGroup: {id} holds {units.Length} feature(s)");
    }

    internal string Id { get; }

    internal bool IsEnabled()
    {
        bool enabled = ModSettings.FeatureOn(_switch());
        if (RuleLog.IsOn() && ModLog.IsDue($"FeatureGroup.{Id}", RuleLog.DetailSeconds))
        {
            ModLog.Every($"FeatureGroup.{Id}", RuleLog.DetailSeconds, $"FeatureGroup.IsEnabled: {Id} -> {enabled}");
        }

        return enabled;
    }

    /// <summary>Expected outcome: true when no feature is left half way; one that failed is off by itself.</summary>
    internal bool Start()
    {
        bool settled = SignalAll(FeatureSignal.SwitchedOn, true);
        ModLog.Verbose($"FeatureGroup.Start: {Id} returns {settled}");
        return settled;
    }

    /// <summary>Expected outcome: true when no feature is left half way.</summary>
    internal bool Stop()
    {
        bool settled = SignalAll(FeatureSignal.SwitchedOff, false);
        ModLog.Verbose($"FeatureGroup.Stop: {Id} returns {settled}");
        return settled;
    }

    private bool SignalAll(FeatureSignal signal, bool wanted)
    {
        foreach (FeatureUnit unit in _units)
        {
            unit.Wanted = wanted;
            unit.Signal(signal, null);
            if (wanted && FeatureBook.InWorld)
            {
                FeatureBook.LookForRival(unit);
                FeatureBook.Enter(unit);
            }
        }

        bool settled = _units.All(unit => unit.State != FeatureState.Starting);
        ModLog.State(Id, wanted ? "off" : "on", wanted ? "on" : "off",
            string.Join(", ", _units.Select(unit => $"{unit.Id} {unit.State}")));
        return settled;
    }
}
