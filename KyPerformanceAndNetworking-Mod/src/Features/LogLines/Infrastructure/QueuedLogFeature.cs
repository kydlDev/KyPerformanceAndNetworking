// QueuedLogFeature.cs - The file of the log is written by another core (FND-14). Off by default.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.LogLines.Infrastructure;

/// <summary>The file of the log is written by another core (FND-14). Off by default.</summary>
internal sealed class QueuedLogFeature : IFeature
{
    internal const string FeatureId = "queued-log";
    private readonly FeatureGroup _group;

    internal QueuedLogFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.LogOnAnotherCore, Queue);
        ModLog.Verbose($"QueuedLogFeature: made, id={Id}");
    }

    /// <summary>FND-14: has a switch of its own.</summary>
    internal static FeatureUnit Queue { get; } = FeatureUnits.Make("FND-14", () => { },
        new ListenerPart("QueuedLog", QueuedLog.Begin, QueuedLog.End),
        new ListenerPart("LimitedLog", LimitedLog.Begin, LimitedLog.End));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("QueuedLogFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("QueuedLogFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("QueuedLogFeature.Stop", _group.Stop());
    }
}
