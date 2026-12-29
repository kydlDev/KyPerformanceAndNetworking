// EditUnits.cs - What the server changes on objects of others, and content that did not change.

using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>What the server changes on objects of others, and content that did not change.</summary>
internal static class EditUnits
{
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

    /// <summary>NET-32: blocks of bytes with the same content; works inside the patch of NET-23.</summary>
    internal static FeatureUnit Blocks { get; } = FeatureUnits.Make("NET-32", () => { },
        new ListenerPart("SameBytes", () => { }, () => { }));
}
