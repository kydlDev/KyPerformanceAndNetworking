// BuildingsFeature.cs - Checks building pieces with less work and evenly spread (SIM-01 to SIM-05).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

/// <summary>Checks building pieces with less work and evenly spread (SIM-01 to SIM-05).</summary>
internal sealed class BuildingsFeature : IFeature
{
    internal const string FeatureId = "buildings";
    private readonly FeatureGroup _group;

    internal BuildingsFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.LighterBuildingChecks, Added, Support, Hold, Roofs,
            Round, Appearance, Tenants, Snow, Border, Settled, Sleep, Looks);
        ModLog.Verbose($"BuildingsFeature: made, id={Id}");
    }

    /// <summary>SIM-37: the look of each stone is set once.</summary>
    internal static FeatureUnit Looks { get; } = FeatureUnits.Make("SIM-37", WaitingLooks.Forget,
        new HarmonyPatchPart("SIM-37", typeof(LookWaitsPatch), "loading stones of the Ashlands takes longer",
            "MaterialMan.QueuePropertyUpdate"),
        new HarmonyPatchPart("SIM-37", typeof(LooksSetPatch), "loading stones of the Ashlands takes longer",
            "MaterialMan.Update"),
        new HarmonyPatchPart("SIM-37", typeof(StoneLookPatch), "loading stones of the Ashlands takes longer",
            "RandomMaterialValues.CheckMaterial"));

    /// <summary>BIO-01: snow that settles is told in steps.</summary>
    internal static FeatureUnit Snow { get; } = FeatureUnits.Make("BIO-01", SettlingSnow.Forget,
        new HarmonyPatchPart("BIO-01", typeof(SettlingSnowPatch), "snow on buildings is sent and saved every second",
            "WearNTear.UpdateWear"));

    /// <summary>NET-33: support of pieces that are left behind; works inside the patch of BIO-01.</summary>
    internal static FeatureUnit Border { get; } = FeatureUnits.Make("NET-33", () => { },
        new ListenerPart("BorderSupport", () => { }, () => { }));

    /// <summary>NET-42: support is stored when it has settled; works inside a patch of SIM-01.</summary>
    internal static FeatureUnit Settled { get; } = FeatureUnits.Make("NET-42", SettledSupport.Finish,
        new ListenerPart("SettledSupport", () => FeatureBook.Ticked += SettledSupport.Round, () =>
        {
            FeatureBook.Ticked -= SettledSupport.Round;
            SettledSupport.Finish();
        }));

    /// <summary>SIM-27: pieces where nothing happens are left out for a while; works inside SIM-02.</summary>
    internal static FeatureUnit Sleep { get; } = FeatureUnits.Make("SIM-27", SleepingPieces.Forget,
        new ListenerPart("FallenPieces", () => Changes.PieceGone += SleepingPieces.Gone,
            () => Changes.PieceGone -= SleepingPieces.Gone));

    /// <summary>FND-01: where building pieces were added.</summary>
    internal static FeatureUnit Added { get; } = FeatureUnits.Make("FND-01b", NewPieces.Forget,
        new HarmonyPatchPart("FND-01b", typeof(PieceAddedPatch), "building pieces are checked more often",
            "WearNTear.Awake"));

    /// <summary>SIM-01: nothing falls while its support is still loading.</summary>
    internal static FeatureUnit Hold { get; } = FeatureUnits.Make("SIM-01b", LoadingHold.Forget,
        new HarmonyPatchPart("SIM-01b", typeof(LoadingHoldPatch), "pieces can break while a base is loading",
            "WearNTear.HaveSupport"));

    /// <summary>SIM-03: a piece in the open looks for a roof only when something was built.</summary>
    internal static FeatureUnit Roofs { get; } = FeatureUnits.Make("SIM-03", OpenSky.Forget,
        new HarmonyPatchPart("SIM-03", typeof(RainRoofPatch), "pieces look for a roof every few seconds",
            "WearNTear.HaveRoof"),
        new HarmonyPatchPart("SIM-03", typeof(AshRoofPatch), "pieces look for a roof every few seconds",
            "WearNTear.HaveAshRoof"));

    /// <summary>SIM-01: a piece whose ground and neighbours did not change needs no new support check.</summary>
    internal static FeatureUnit Support { get; } = FeatureUnits.Make("SIM-01", () =>
        {
            GroundSupport.Forget();
            NeighbourSupport.Forget();
        },
        new ListenerPart("GoneSupport", () => Changes.PieceGone += ForgetSupport,
            () => Changes.PieceGone -= ForgetSupport),
        new HarmonyPatchPart("SIM-01", typeof(SupportClearedPatch), "support is checked the game's way",
            "WearNTear.ClearCachedSupport"),
        new HarmonyPatchPart("SIM-01", typeof(GroundSupportPatch), "support is checked the game's way",
            "WearNTear.UpdateSupport"),
        new HarmonyPatchPart("SIM-01", typeof(SettledSupportPatch), "support is stored at every step",
            "WearNTear.UpdateSupport"),
        new HarmonyPatchPart("SIM-01", typeof(GroundChangedPatch), "support is checked the game's way",
            "Heightmap.Regenerate"));

    /// <summary>SIM-05: all pieces on a piece of ground are one group.</summary>
    internal static FeatureUnit Tenants { get; } = FeatureUnits.Make("SIM-05", GroundTenants.Forget,
        new ListenerPart("GoneTenants", () => Changes.PieceGone += GroundTenants.Gone,
            () => Changes.PieceGone -= GroundTenants.Gone),
        new HarmonyPatchPart("SIM-05", typeof(GroundTenantsPatch), "loading and leaving a town makes a lot of garbage",
            "WearNTear.Start"));

    /// <summary>SIM-02: the checks of all pieces, spread over a second.</summary>
    internal static FeatureUnit Round { get; } = FeatureUnits.Make("SIM-02", WearSpread.Forget,
        new HarmonyPatchPart("SIM-02", typeof(WearSpreadPatch), "pieces are checked at the game's pace",
            "WearNTearUpdater.UpdateWearNTear"));

    /// <summary>SIM-04: a look is only set when it changed.</summary>
    internal static FeatureUnit Appearance { get; } = FeatureUnits.Make("SIM-04", PieceAppearancePatch.Forget,
        new ListenerPart("GoneLooks", () => Changes.PieceGone += PieceAppearancePatch.Gone,
            () => Changes.PieceGone -= PieceAppearancePatch.Gone),
        new HarmonyPatchPart("SIM-04", typeof(PieceAppearancePatch), "looks are set again on every check",
            "WearNTear.UpdateVisual"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("BuildingsFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("BuildingsFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("BuildingsFeature.Stop", _group.Stop());
    }

    private static void ForgetSupport(WearNTear piece)
    {
        GroundSupport.Gone(piece);
        NeighbourSupport.Gone(piece);
        if (RuleLog.Due("BuildingsFeature.ForgetSupport", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BuildingsFeature.ForgetSupport", RuleLog.DetailSeconds,
                $"BuildingsFeature.ForgetSupport: {piece.name}");
        }
    }
}
