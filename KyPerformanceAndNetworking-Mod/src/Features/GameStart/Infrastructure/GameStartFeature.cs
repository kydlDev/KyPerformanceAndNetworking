// GameStartFeature.cs - A faster start with many mods (STR-21).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.GameStart.Infrastructure;

/// <summary>A faster start with many mods (STR-21).</summary>
internal sealed class GameStartFeature : IFeature
{
    internal const string FeatureId = "game-start";
    private readonly FeatureGroup _group;

    internal GameStartFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.SettingsFilesOnce, Settings);
        ModLog.Verbose($"GameStartFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled() => _group.IsEnabled();

    public bool Start() => _group.Start();

    public bool Stop() => _group.Stop();

    /// <summary>FND-15: errors of other mods, see <see cref="ForeignStepsFeature" />.</summary>
    internal static FeatureUnit Foreign { get; } = FeatureUnits.Make("FND-15", () => { }, new ForeignStepsPart());

    /// <summary>STR-21: settings files. Off by default until it was tried with a large pack.</summary>
    internal static FeatureUnit Settings { get; } = FeatureUnits.Make("STR-21", SettingsFiles.Finish,
        new HarmonyPatchPart("STR-21", typeof(SettingsOpenedPatch), "settings files are written once per setting",
            "ConfigFile..ctor"),
        new HarmonyPatchPart("STR-21", typeof(MainMenuPatch), "settings files are written once per setting",
            "FejdStartup.Awake"));
}
