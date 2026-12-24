// QuietSaveFeature.cs - Saving without a hitch for the player: a calm moment and a quick map (SAV-04, SAV-05).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Saving.Infrastructure;

/// <summary>Saving without a hitch for the player: a calm moment and a quick map (SAV-04, SAV-05).</summary>
internal sealed class QuietSaveFeature : IFeature
{
    internal const string FeatureId = "quiet-save";
    private readonly FeatureGroup _group;

    internal QuietSaveFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.SaveAtCalmMoment, Moment, Map);
        ModLog.Verbose($"QuietSaveFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled() => _group.IsEnabled();

    public bool Start() => _group.Start();

    public bool Stop() => _group.Stop();

    /// <summary>SAV-05: the automatic save of a host waits for a calm moment.</summary>
    internal static FeatureUnit Moment { get; } = FeatureUnits.Make("SAV-05", AutosaveMoment.Forget,
        new HarmonyPatchPart("SAV-05", typeof(AutosavePatch), "the automatic save comes in the middle of a fight",
            "Game.UpdateSaving"));

    /// <summary>SAV-04, first part: the map in the character file.</summary>
    internal static FeatureUnit Map { get; } = FeatureUnits.Make("SAV-04", MapPack.Forget,
        new HarmonyPatchPart("SAV-04", typeof(MapPackPatch), "saving a character takes longer",
            "Minimap.GetMapData"));
}
