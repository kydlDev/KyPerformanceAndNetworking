// SceneryUnits.cs - What stands around: buildings, trees, lamps and their particles.

using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>What stands around: buildings, trees, lamps and their particles.</summary>
internal static class SceneryUnits
{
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

    /// <summary>REN-04: a session without our own drawing after a crash of the graphics driver.</summary>
    internal static FeatureUnit Guard { get; } = FeatureUnits.Make("REN-04", CrashGuard.End,
        new ListenerPart("CrashGuard", () => FeatureBook.Listen(CrashGuard.Round),
            () => FeatureBook.Quit(CrashGuard.Round)));

    /// <summary>REN-36: far blocks are only a mesh; a part of the blocks of buildings.</summary>
    internal static FeatureUnit FarMeshes { get; } = FeatureUnits.Make("REN-36", HeldBlocks.Forget,
        new HarmonyPatchPart("REN-36", typeof(FireShelterPatch), "rain puts out far fires", "Fireplace.CheckWet"));

    /// <summary>REN-03: equal trees and rocks in one go; has a switch of its own.</summary>
    internal static FeatureUnit Equal { get; } = FeatureUnits.Make("REN-03", EqualThings.Forget);

    /// <summary>BIO-02: models of a point or two; has a switch of its own.</summary>
    internal static FeatureUnit TinyFar { get; } = FeatureUnits.Make("BIO-02", FarPictures.Tiny.Forget,
        new ListenerPart("TinyThings", () => FeatureBook.Listen(FarPictures.TinyRound),
            () => FeatureBook.Quit(FarPictures.TinyRound)));

    /// <summary>FIX-28: mist by time; has a switch of its own.</summary>
    internal static FeatureUnit Mist { get; } = FeatureUnits.Make("FIX-28", MistPacePatch.Forget,
        new HarmonyPatchPart("FIX-28", typeof(MistPacePatch), "more frames make more mist", "MistEmitter.Update"),
        new HarmonyPatchPart("FIX-28", typeof(MistClockPatch), "more frames make more mist", "ParticleMist.Update"));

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
        new ListenerPart("FarParticles", () => FeatureBook.Listen(FarPictures.ParticlesRound),
            () => FeatureBook.Quit(FarPictures.ParticlesRound)));

    /// <summary>REN-07: shadows of small far things; has a switch of its own.</summary>
    internal static FeatureUnit Small { get; } = FeatureUnits.Make("REN-07", SmallShadows.Forget,
        new ListenerPart("SmallShadows", () => FeatureBook.Listen(SmallShadows.Round),
            () => FeatureBook.Quit(SmallShadows.Round)));
}
