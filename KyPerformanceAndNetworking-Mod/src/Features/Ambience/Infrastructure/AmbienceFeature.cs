// AmbienceFeature.cs - Sounds and lights that nobody hears or sees cost nothing (SIM-20, REN-09).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Ambience.Infrastructure;

/// <summary>Sounds and lights that nobody hears or sees cost nothing (SIM-20, REN-09).</summary>
internal sealed class AmbienceFeature : IFeature
{
    internal const string FeatureId = "ambience";
    private readonly FeatureGroup _group;

    internal AmbienceFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.LighterLightsAndSounds, Sounds, Lights, Texts,
            Grass, Mist, WeatherUnits.Reflections, WeatherUnits.Water,
            SmokeBodies, Listeners, Portals);
        ModLog.Verbose($"AmbienceFeature: made, id={Id}");
    }

    /// <summary>REN-09: the flicker of lights out of the picture.</summary>
    internal static FeatureUnit Lights { get; } = FeatureUnits.Make("REN-09", LightView.Forget,
        new HarmonyPatchPart("REN-09", typeof(LightFlickerPatch), "every torch flickers, seen or not",
            "LightFlicker.CustomUpdate"));

    /// <summary>REN-10: grass over several frames.</summary>
    internal static FeatureUnit Grass { get; } = FeatureUnits.Make("REN-10", () => { },
        new HarmonyPatchPart("REN-10", typeof(GrassTurnsPatch), "changed ground makes all its grass in one frame",
            "ClutterSystem.GeneratePatches"),
        new HarmonyPatchPart("REN-10", typeof(GrassMadePatch), "changed ground makes all its grass in one frame",
            "ClutterSystem.GenerateVegPatch"));

    /// <summary>SIM-23: damage numbers.</summary>
    internal static FeatureUnit Texts { get; } = FeatureUnits.Make("SIM-23", () => { },
        new HarmonyPatchPart("SIM-23", typeof(TextsFadePatch), "faded damage numbers are moved on and on",
            "DamageText.UpdateWorldTexts"),
        new HarmonyPatchPart("SIM-23", typeof(TextsLimitPatch), "faded damage numbers are moved on and on",
            "DamageText.AddInworldText"));

    /// <summary>SIM-20: sounds out of hearing.</summary>
    internal static FeatureUnit Sounds { get; } = FeatureUnits.Make("SIM-20", FarSounds.Forget,
        new ListenerPart("FarSounds", () => FeatureBook.Listen(FarSounds.Look),
            () => FeatureBook.Quit(FarSounds.Look)));

    /// <summary>REN-11: the places of mist sources are read once per round.</summary>
    internal static FeatureUnit Mist { get; } = FeatureUnits.Make("REN-11", MistPlaces.Forget,
        new HarmonyPatchPart("REN-11", typeof(MistAroundPatch), "making mist costs much time", "ParticleMist.Emit"),
        new HarmonyPatchPart("REN-11", typeof(MistFarPatch), "making mist costs much time", "ParticleMist.MisterEmit"),
        new HarmonyPatchPart("REN-11", typeof(InMistPatch), "making mist costs much time", "Mister.InsideMister"),
        new HarmonyPatchPart("REN-11", typeof(InOtherMistPatch), "making mist costs much time",
            "Mister.IsInsideOtherMister"),
        new HarmonyPatchPart("REN-11", typeof(InOtherLightPatch), "making mist costs much time",
            "ParticleMist.IsInsideOtherDemister"));

    /// <summary>SIM-28: the smoke of very many fires.</summary>
    internal static FeatureUnit SmokeBodies { get; } = FeatureUnits.Make("SIM-28", SmokeLimitPatch.Forget,
        new HarmonyPatchPart("SIM-28", typeof(SmokeLimitPatch), "hundreds of fires freeze the game",
            "SmokeSpawner.CustomUpdate"),
        new HarmonyPatchPart("SIM-28", typeof(FadingSmokePatch), "hundreds of fires freeze the game",
            "Smoke.StartFadeOut"));

    /// <summary>SIM-39: portals whose colour is settled.</summary>
    internal static FeatureUnit Portals { get; } = FeatureUnits.Make("SIM-39", () => { },
        new HarmonyPatchPart("SIM-39", typeof(PortalColourPatch), "every portal sets its colour in every frame",
            "TeleportWorld.Update"));

    /// <summary>SIM-29: one listener for all flickering lights.</summary>
    internal static FeatureUnit Listeners { get; } = FeatureUnits.Make("SIM-29", () => { },
        new ListenerPart("LightListeners", LightListeners.Begin, LightListeners.End),
        new HarmonyPatchPart("SIM-29", typeof(LightListensPatch), "coming to a place with many lamps makes garbage",
            "LightFlicker.OnEnable"),
        new HarmonyPatchPart("SIM-29", typeof(LightLeavesPatch), "leaving a place with many lamps makes garbage",
            "LightFlicker.OnDisable"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("AmbienceFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("AmbienceFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("AmbienceFeature.Stop", _group.Stop());
    }
}
