// QuietSaveFeature.cs - Saving without a hitch for the player: a calm moment and a quick map (SAV-04, SAV-05).

using BepInEx;
using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Saving.Infrastructure;

/// <summary>Saving without a hitch: a calm moment, a quick map, less memory (SAV-04, SAV-05, SAV-15).</summary>
internal sealed class QuietSaveFeature : IFeature
{
    internal const string FeatureId = "quiet-save";
    private readonly FeatureGroup _group;

    internal QuietSaveFeature()
    {
        // a dedicated server has no cloud: the class for it is not even part of its files
        bool hasCloud = Paths.ProcessName != "valheim_server";
        FeatureUnit[] units = hasCloud ? new[] { Moment, Map, Cloud } : new[] { Moment, Map };
        _group = new FeatureGroup(FeatureId, () => ModSettings.SaveAtCalmMoment, units);
        ModLog.Verbose($"QuietSaveFeature: made, id={Id}, cloud={hasCloud}");
    }

    /// <summary>SAV-05: the automatic save of a host waits for a calm moment.</summary>
    internal static FeatureUnit Moment { get; } = FeatureUnits.Make("SAV-05", AutosaveMoment.Forget,
        new HarmonyPatchPart("SAV-05", typeof(AutosavePatch), "the automatic save comes in the middle of a fight",
            "Game.UpdateSaving"));

    /// <summary>SAV-04, first part: the map in the character file.</summary>
    internal static FeatureUnit Map { get; } = FeatureUnits.Make("SAV-04", MapPack.Forget,
        new SaveFormatPart(),
        new HarmonyPatchPart("SAV-04", typeof(MapPackPatch), "saving a character takes longer",
            "Minimap.GetMapData"));

    /// <summary>SAV-15: files on their way into the cloud.</summary>
    internal static FeatureUnit Cloud { get; } = FeatureUnits.Make("SAV-15", () => { },
        new SaveFormatPart(),
        new HarmonyPatchPart("SAV-15", typeof(CloudBlockPatch), "a cloud save takes 100 MB for every file",
            "SteamCloud.WriteFile"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("QuietSaveFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("QuietSaveFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("QuietSaveFeature.Stop", _group.Stop());
    }
}
