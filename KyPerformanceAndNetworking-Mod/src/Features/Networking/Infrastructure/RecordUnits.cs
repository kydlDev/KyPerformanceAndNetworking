// RecordUnits.cs - Which changes of the records are worth sending at all.

using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>Which changes of the records are worth sending at all.</summary>
internal static class RecordUnits
{
    /// <summary>NET-07: what only trembles or floats is told less often.</summary>
    internal static FeatureUnit Movers { get; } = FeatureUnits.Make("NET-07", QuietMovers.Forget,
        new HarmonyPatchPart("NET-07", typeof(QuietMoverPatch), "every trembling is sent", "ZSyncTransform." +
            "CustomLateUpdate"),
        new HarmonyPatchPart("NET-07", typeof(SpeedNoisePatch), "every trembling is sent", "Character.SyncVelocity"));

    /// <summary>NET-44: how a creature leans is told when it can be seen.</summary>
    internal static FeatureUnit Tilts { get; } = FeatureUnits.Make("NET-44", () => { },
        new HarmonyPatchPart("NET-44", typeof(TiltNoisePatch), "animals on uneven ground are sent all the time",
            "Character.UpdateGroundTilt"));

    /// <summary>NET-45: birds and fish far from everybody else; works inside the patch of NET-07.</summary>
    internal static FeatureUnit FarAnimals { get; } = FeatureUnits.Make("NET-45", () => { },
        new ListenerPart("FarAnimals", () => { }, () => { }));

    /// <summary>MOT-09: creatures nobody else sees; works inside the patches of NET-07 and NET-44.</summary>
    internal static FeatureUnit Unseen { get; } = FeatureUnits.Make("MOT-09", () => { },
        new ListenerPart("UnseenCreatures", () => { }, () => { }));

    /// <summary>NET-46: the idle sounds of animals stay on the PC that makes them.</summary>
    internal static FeatureUnit IdleSounds { get; } = FeatureUnits.Make("NET-46", () => { },
        new HarmonyPatchPart("NET-46", typeof(IdleSoundPatch), "every idle sound of an animal goes to every player",
            "BaseAI.DoIdleSound"));

    /// <summary>NET-07: fires store their fuel less often.</summary>
    internal static FeatureUnit Fires { get; } = FeatureUnits.Make("NET-07b", SlowFires.Forget,
        new HarmonyPatchPart("NET-07b", typeof(SlowFirePatch), "every fire is sent every two seconds",
            "Fireplace.UpdateFireplace"));

    /// <summary>NET-07: changed ground is stored once per frame.</summary>
    internal static FeatureUnit Ground { get; } = FeatureUnits.Make("NET-07c", GroundSaves.Forget,
        new HarmonyPatchPart("NET-07c", typeof(GroundSavePatch), "ground is stored for every single change",
            "TerrainComp.Save"),
        new HarmonyPatchPart("NET-07c", typeof(GroundFlushPatch), "ground is stored for every single change",
            "TerrainComp.Update"));

    /// <summary>NET-23: what the server changes on somebody else's object stays changed.</summary>
    internal static FeatureUnit Edits { get; } = FeatureUnits.Make("NET-23", ServerEdits.Forget,
        new ListenerPart("Rounds", () => FeatureBook.Listen(ServerEdits.Round),
            () => FeatureBook.Quit(ServerEdits.Round)),
        new HarmonyPatchPart("NET-23", typeof(PingSentPatch), "changes of the server can get lost", "ZRpc.Update"),
        new HarmonyPatchPart("NET-23", typeof(PingBackPatch), "changes of the server can get lost", "ZRpc.ReceivePing"),
        new HarmonyPatchPart("NET-23", typeof(ServerSetsFloatPatch), "changes of the server can get lost", "ZDO.Set"),
        new HarmonyPatchPart("NET-23", typeof(ServerSetsVectorPatch), "changes of the server can get lost", "ZDO.Set"),
        new HarmonyPatchPart("NET-23", typeof(ServerSetsRotationPatch), "changes of the server can get lost", "ZDO.Se" +
            "t"),
        new HarmonyPatchPart("NET-23", typeof(ServerSetsIntPatch), "changes of the server can get lost", "ZDO.Set"),
        new HarmonyPatchPart("NET-23", typeof(ServerSetsLongPatch), "changes of the server can get lost", "ZDO.Set"),
        new HarmonyPatchPart("NET-23", typeof(ServerSetsTextPatch), "changes of the server can get lost", "ZDO.Set"),
        new HarmonyPatchPart("NET-23", typeof(ServerSetsBytesPatch), "changes of the server can get lost", "ZDO.Set"));

    /// <summary>NET-30: the insides of dungeons wait until somebody comes near; works inside NET-06.</summary>
    internal static FeatureUnit Insides { get; } = FeatureUnits.Make("NET-30", QuietInsides.Forget,
        new ListenerPart("QuietInsides", () =>
        {
            PeerRecords.KeepsBack = QuietInsides.Waits;
            FeatureBook.Listen(QuietInsides.Round);
        }, () =>
        {
            PeerRecords.KeepsBack = null;
            FeatureBook.Quit(QuietInsides.Round);
        }));

    /// <summary>NET-37: all objects of one kind, for the mods of a server that ask for them again and again.</summary>
    internal static FeatureUnit Kinds { get; } = FeatureUnits.Make("NET-37", KindSearch.Forget,
        new ListenerPart("KindSearch", () =>
        {
            Changes.ZoneChanges += KindSearch.Heard;
            Changes.Received += KindSearch.Heard;
        }, () =>
        {
            Changes.ZoneChanges -= KindSearch.Heard;
            Changes.Received -= KindSearch.Heard;
        }),
        new HarmonyPatchPart("NET-37", typeof(RecordKindPatch), "a search for one kind goes through the whole world",
            "ZDO.SetPrefab"),
        new HarmonyPatchPart("NET-37", typeof(KindSearchPatch), "a search for one kind goes through the whole world",
            "ZDOMan.GetAllZDOsWithPrefabIterative"));

    /// <summary>NET-32: blocks of bytes with the same content; works inside the patch of NET-23.</summary>
    internal static FeatureUnit Blocks { get; } = FeatureUnits.Make("NET-32", () => { },
        new ListenerPart("SameBytes", () => { }, () => { }));
}
