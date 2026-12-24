// MemoryFeature.cs - Memory is cleaned up when nobody notices it (SAV-08, 09, 11, 12).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Memory.Infrastructure;

/// <summary>Memory is cleaned up when nobody notices it (SAV-08, 09, 11, 12).</summary>
internal sealed class MemoryFeature : IFeature
{
    internal const string FeatureId = "memory";
    private readonly FeatureGroup _group;

    internal MemoryFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.CalmerMemoryCleanup, Collecting, Unloading,
            Deleted, Leaving, Copies);
        Collecting.EnterWorld = Garbage.Enter;
        ModLog.Verbose($"MemoryFeature: made, id={Id}");
    }

    /// <summary>SAV-12: garbage waits while loading and in a fight.</summary>
    internal static FeatureUnit Collecting { get; } = FeatureUnits.Make("SAV-12", Garbage.Forget,
        new ListenerPart("Garbage", () =>
        {
            FeatureBook.Ticked += Garbage.Round;
            Arrival.Ready += Garbage.ScreenEnds;
        }, () =>
        {
            FeatureBook.Ticked -= Garbage.Round;
            Arrival.Ready -= Garbage.ScreenEnds;
        }));

    /// <summary>SAV-11: the hourly cleanup waits for a good moment.</summary>
    internal static FeatureUnit Unloading { get; } = FeatureUnits.Make("SAV-11", UnusedThings.Forget,
        new ListenerPart("UnusedThings", () => FeatureBook.Ticked += UnusedThings.Round,
            () => FeatureBook.Ticked -= UnusedThings.Round),
        new HarmonyPatchPart("SAV-11", typeof(HourlyCleanupPatch), "the game freezes for a moment every hour",
            "Game.CollectResourcesCheckPeriodic"));

    /// <summary>SAV-09: the server's list of deleted objects.</summary>
    internal static FeatureUnit Deleted { get; } = FeatureUnits.Make("SAV-09", DeletedObjects.Forget,
        new ListenerPart("DeletedObjects", () => FeatureBook.Ticked += DeletedObjects.Round,
            () => FeatureBook.Ticked -= DeletedObjects.Round));

    /// <summary>SAV-08: what stays of a world that was left.</summary>
    internal static FeatureUnit Leaving { get; } = FeatureUnits.Make("SAV-08", () => { },
        new HarmonyPatchPart("SAV-08", typeof(WorldLeftPatch), "memory of a world that was left stays in use",
            "ZDOMan.ShutDown"));

    /// <summary>SAV-10: copies of shapes and materials.</summary>
    internal static FeatureUnit Copies { get; } = FeatureUnits.Make("SAV-10", () => { },
        new HarmonyPatchPart("SAV-10", typeof(DepositCopyPatch), "copies stay in memory for up to an hour",
            "MineRock5.Awake"),
        new HarmonyPatchPart("SAV-10", typeof(WaterCopyPatch), "copies stay in memory for up to an hour",
            "WaterVolume.SetupMaterial"),
        new HarmonyPatchPart("SAV-10", typeof(TrailCopyPatch), "copies stay in memory for up to an hour",
            "MeleeWeaponTrail.Start"),
        new HarmonyPatchPart("SAV-10", typeof(RagdollCopyPatch), "copies stay in memory for up to an hour",
            "Ragdoll.Awake"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("MemoryFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("MemoryFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("MemoryFeature.Stop", _group.Stop());
    }
}
