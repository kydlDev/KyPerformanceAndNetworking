// LogLinesFeature.cs - A warning or error that comes again and again is written once (FND-18).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.LogLines.Infrastructure;

/// <summary>A warning or error that comes again and again is written once (FND-18).</summary>
internal sealed class LogLinesFeature : IFeature
{
    internal const string FeatureId = "log-lines";
    private const string Lost = "a fault that comes thousands of times fills the log and slows the game";
    private readonly FeatureGroup _group;

    internal LogLinesFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.RepeatedLinesOnce, Repeated);
        ModLog.Verbose($"LogLinesFeature: made, id={Id}");
    }

    /// <summary>FND-18: the file and the console, each in front of its writer.</summary>
    internal static FeatureUnit Repeated { get; } = FeatureUnits.Make("FND-18", LogReport.Write,
        new ListenerPart("LogReport", LogReport.Begin, LogReport.End),
        new HarmonyPatchPart("FND-18", typeof(LogFilePatch), Lost, "DiskLogListener.LogEvent")
        {
            WorksBesideOthers = true
        },
        new HarmonyPatchPart("FND-18", typeof(LogConsolePatch), Lost, "ConsoleLogListener.LogEvent")
        {
            WorksBesideOthers = true
        });

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("LogLinesFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("LogLinesFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("LogLinesFeature.Stop", _group.Stop());
    }
}
