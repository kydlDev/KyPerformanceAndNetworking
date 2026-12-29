// FileWatchFeature.cs - Folders with settings are looked at less often (C09). Off by default.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.GameStart.Infrastructure;

/// <summary>Folders with settings are looked at less often (C09). Off by default.</summary>
internal sealed class FileWatchFeature : IFeature
{
    internal const string FeatureId = "file-watch";
    private readonly FeatureGroup _group;

    internal FileWatchFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.WatchFilesLessOften, Files);
        ModLog.Verbose($"FileWatchFeature: made, id={Id}");
    }

    /// <summary>C09: has a switch of its own.</summary>
    internal static FeatureUnit Files { get; } = FeatureUnits.Make("C09-files", FileWatch.Forget,
        new HarmonyPatchPart("C09-files", typeof(FileWatchPatch), "folders with settings are listed all the time",
            "DefaultWatcher.UpdateDataAndDispatch"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("FileWatchFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("FileWatchFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("FileWatchFeature.Stop", _group.Stop());
    }
}
