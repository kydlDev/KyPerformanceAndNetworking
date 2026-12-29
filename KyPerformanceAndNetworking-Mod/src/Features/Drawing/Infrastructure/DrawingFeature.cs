// DrawingFeature.cs - Less work for the far picture (REN-01, 02, 07, 21).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Less work for the far picture (REN-01, 02, 07, 21).</summary>
internal sealed class DrawingFeature : IFeature
{
    internal const string FeatureId = "drawing";
    private readonly FeatureGroup _group;

    internal DrawingFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.FarBuildingsAsBlocks, Far, FarMeshes);
        ModLog.Verbose($"DrawingFeature: made, id={Id}");
    }

    /// <summary>REN-02: blocks of buildings.</summary>
    internal static FeatureUnit Far { get; } = FeatureUnits.Make("REN-02", FarBuildings.Forget,
        new ListenerPart("FarBuildings", () => FeatureBook.Listen(FarBuildings.Round),
            () => FeatureBook.Quit(FarBuildings.Round)),
        new ListenerPart("GonePieces", () => Changes.PieceGone += FarBuildings.Gone,
            () => Changes.PieceGone -= FarBuildings.Gone),
        new HarmonyPatchPart("REN-02", typeof(PiecePointedPatch), "buildings are drawn piece by piece",
            "WearNTear.Highlight"),
        new HarmonyPatchPart("REN-02", typeof(PieceWornPatch), "buildings are drawn piece by piece",
            "WearNTear.SetHealthVisual"));

    /// <summary>REN-36: far blocks are only a mesh; a part of the blocks of buildings.</summary>
    internal static FeatureUnit FarMeshes { get; } = FeatureUnits.Make("REN-36", HeldBlocks.Forget,
        new HarmonyPatchPart("REN-36", typeof(FireShelterPatch), "rain puts out far fires", "Fireplace.CheckWet"));

    /// <summary>REN-03: equal trees and rocks in one go; has a switch of its own.</summary>
    internal static FeatureUnit Equal { get; } = FeatureUnits.Make("REN-03", EqualThings.Forget);

    /// <summary>BIO-02: models of a point or two; has a switch of its own.</summary>
    internal static FeatureUnit TinyFar { get; } = FeatureUnits.Make("BIO-02", FarPictures.Tiny.Forget,
        new ListenerPart("TinyThings", () => FeatureBook.Listen(FarPictures.Tiny.Round),
            () => FeatureBook.Quit(FarPictures.Tiny.Round)));

    /// <summary>FIX-28: mist by time; has a switch of its own.</summary>
    internal static FeatureUnit Mist { get; } = FeatureUnits.Make("FIX-28", MistPacePatch.Forget,
        new HarmonyPatchPart("FIX-28", typeof(MistPacePatch), "more frames make more mist", "MistEmitter.Update"),
        new HarmonyPatchPart("FIX-28", typeof(MistClockPatch), "more frames make more mist", "ParticleMist.Update"));

    /// <summary>REN-12: reflections only when something changed; belongs to the lighter lights.</summary>
    internal static FeatureUnit Reflections { get; } = FeatureUnits.Make("REN-12", ReflectionPatch.Forget,
        new HarmonyPatchPart("REN-12", typeof(ReflectionPatch), "reflections are drawn every three seconds",
            "ReflectionUpdate.Update"));

    /// <summary>REN-31: water below the ground, and lamps above water; belongs to the lighter lights.</summary>
    internal static FeatureUnit Water { get; } = FeatureUnits.Make("REN-31", LowWater.Forget,
        new ListenerPart("LowWater", () => FeatureBook.Listen(LowWater.Round),
            () => FeatureBook.Quit(LowWater.Round)));

    /// <summary>REN-14: no text on far signs; has a switch of its own.</summary>
    internal static FeatureUnit SignText { get; } = FeatureUnits.Make("REN-14", SignTexts.Forget,
        new ListenerPart("SignTexts", () => FeatureBook.Listen(SignTexts.Round),
            () => FeatureBook.Quit(SignTexts.Round)));

    /// <summary>REN-14: far flames share a few running ones; has a switch of its own.</summary>
    internal static FeatureUnit FlamesShared { get; } = FeatureUnits.Make("REN-14b", SharedFlames.Forget,
        new ListenerPart("SharedFlames", () => FeatureBook.Listen(SharedFlames.Round),
            () => FeatureBook.Quit(SharedFlames.Round)));

    /// <summary>REN-05: things behind walls; has a switch of its own.</summary>
    internal static FeatureUnit BehindWalls { get; } = FeatureUnits.Make("REN-05", HiddenThings.Forget,
        new ListenerPart("HiddenThings", () => FeatureBook.Listen(HiddenThings.Round),
            () => FeatureBook.Quit(HiddenThings.Round)),
        new ListenerPart("GoneWalls", () => Changes.PieceGone += HiddenThings.WallGone,
            () => Changes.PieceGone -= HiddenThings.WallGone));

    /// <summary>REN-08: far glowing plants give no light; has a switch of its own.</summary>
    internal static FeatureUnit PlantGlow { get; } = FeatureUnits.Make("REN-08", FarPlantLights.Forget,
        new ListenerPart("FarPlantLights", () => FeatureBook.Listen(FarPlantLights.Round),
            () => FeatureBook.Quit(FarPlantLights.Round)));

    /// <summary>BIO-03: particles that are a small spot; has a switch of its own.</summary>
    internal static FeatureUnit ParticlesFar { get; } = FeatureUnits.Make("BIO-03", FarPictures.Particles.Forget,
        new ListenerPart("FarParticles", () => FeatureBook.Listen(FarPictures.Particles.Round),
            () => FeatureBook.Quit(FarPictures.Particles.Round)));

    /// <summary>REN-07: shadows of small far things; has a switch of its own.</summary>
    internal static FeatureUnit Small { get; } = FeatureUnits.Make("REN-07", SmallShadows.Forget,
        new ListenerPart("SmallShadows", () => FeatureBook.Listen(SmallShadows.Round),
            () => FeatureBook.Quit(SmallShadows.Round)));

    /// <summary>REN-28: no weather under roofs; has a switch of its own.</summary>
    internal static FeatureUnit DryRooms { get; } = FeatureUnits.Make("REN-28", DryHouses.Forget,
        new ListenerPart("DryHouses", () => FeatureBook.Listen(DryHouses.Round),
            () => FeatureBook.Quit(DryHouses.Round)));

    /// <summary>REN-27: less rain and snow while the player is in a house; has a switch of its own.</summary>
    internal static FeatureUnit RainInHouses { get; } = FeatureUnits.Make("REN-27", HouseRain.Forget,
        new ListenerPart("HouseRain", () => FeatureBook.Listen(HouseRain.Round),
            () => FeatureBook.Quit(HouseRain.Round)));

    /// <summary>REN-34: fewer clouds of storm haze; has a switch of its own.</summary>
    internal static FeatureUnit ThinHaze { get; } = FeatureUnits.Make("REN-34", StormHaze.Forget,
        new ListenerPart("StormHaze", () => FeatureBook.Listen(StormHaze.Round),
            () => FeatureBook.Quit(StormHaze.Round)));

    /// <summary>REN-37: nothing is drawn that the fog hides; has a switch of its own.</summary>
    internal static FeatureUnit BehindFog { get; } = FeatureUnits.Make("REN-37", FogEdge.Forget,
        new ListenerPart("FogEdge", () => FeatureBook.Listen(FogEdge.Round),
            () => FeatureBook.Quit(FogEdge.Round)));

    /// <summary>REN-29: less haze while the player is in a house; has a switch of its own.</summary>
    internal static FeatureUnit HazeInHouses { get; } = FeatureUnits.Make("REN-29", HouseHaze.Forget,
        new HarmonyPatchPart("REN-29", typeof(HouseHazePatch), "the haze of a storm fills rooms", "EnvMan.SetEnv"));

    /// <summary>REN-26: only a share of the smoke is drawn; has a switch of its own.</summary>
    internal static FeatureUnit ThinSmoke { get; } = FeatureUnits.Make("REN-26", SmokeSeenPatch.Forget,
        new HarmonyPatchPart("REN-26", typeof(SmokeSeenPatch), "all smoke is drawn", "Smoke.Awake"));

    /// <summary>REN-13: the next frame starts early; has a switch of its own.</summary>
    internal static FeatureUnit Early { get; } = FeatureUnits.Make("REN-13", EarlyFrame.Forget,
        new ListenerPart("EarlyFrame", () => FeatureBook.Listen(EarlyFrame.Round),
            () => FeatureBook.Quit(EarlyFrame.Round)));

    /// <summary>FND-10: keeps a frame rate; has a switch of its own.</summary>
    internal static FeatureUnit Keeping { get; } = FeatureUnits.Make("FND-10", QualitySteps.Forget,
        new ListenerPart("QualitySteps", () => FeatureBook.Listen(QualitySteps.Round),
            () => FeatureBook.Quit(QualitySteps.Round)));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("DrawingFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("DrawingFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("DrawingFeature.Stop", _group.Stop());
    }
}
