// PieceUnits.cs - The regular checks of building pieces and how they look.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

/// <summary>The regular checks of building pieces and how they look.</summary>
internal static class PieceUnits
{
    /// <summary>SIM-02: the checks of all pieces, spread over a second.</summary>
    internal static FeatureUnit Round { get; } = FeatureUnits.Make("SIM-02", WearSpread.Forget,
        new HarmonyPatchPart("SIM-02", typeof(WearSpreadPatch), "pieces are checked at the game's pace",
            "WearNTearUpdater.UpdateWearNTear"));

    /// <summary>SIM-03: a piece in the open looks for a roof only when something was built.</summary>
    internal static FeatureUnit Roofs { get; } = FeatureUnits.Make("SIM-03", OpenSky.Forget,
        new HarmonyPatchPart("SIM-03", typeof(RainRoofPatch), "pieces look for a roof every few seconds",
            "WearNTear.HaveRoof"),
        new HarmonyPatchPart("SIM-03", typeof(AshRoofPatch), "pieces look for a roof every few seconds",
            "WearNTear.HaveAshRoof"));

    /// <summary>SIM-04: a look is only set when it changed.</summary>
    internal static FeatureUnit Appearance { get; } = FeatureUnits.Make("SIM-04", PieceAppearancePatch.Forget,
        new ListenerPart("GoneLooks", () => Changes.PieceGone += PieceAppearancePatch.Gone,
            () => Changes.PieceGone -= PieceAppearancePatch.Gone),
        new HarmonyPatchPart("SIM-04", typeof(PieceAppearancePatch), "looks are set again on every check",
            "WearNTear.UpdateVisual"));

    /// <summary>BIO-01: snow that settles is told in steps.</summary>
    internal static FeatureUnit Snow { get; } = FeatureUnits.Make("BIO-01", SettlingSnow.Forget,
        new HarmonyPatchPart("BIO-01", typeof(SettlingSnowPatch), "snow on buildings is sent and saved every second",
            "WearNTear.UpdateWear"));

    /// <summary>SIM-37: the look of each stone is set once.</summary>
    internal static FeatureUnit Looks { get; } = FeatureUnits.Make("SIM-37", WaitingLooks.Forget,
        new HarmonyPatchPart("SIM-37", typeof(LookWaitsPatch), "loading stones of the Ashlands takes longer",
            "MaterialMan.QueuePropertyUpdate"),
        new HarmonyPatchPart("SIM-37", typeof(LooksSetPatch), "loading stones of the Ashlands takes longer",
            "MaterialMan.Update"),
        new HarmonyPatchPart("SIM-37", typeof(StoneLookPatch), "loading stones of the Ashlands takes longer",
            "RandomMaterialValues.CheckMaterial"));
}
