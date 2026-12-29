// ConnectionUnits.cs - How players connect and leave.

using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>How players connect and leave.</summary>
internal static class ConnectionUnits
{
    /// <summary>NET-22: what both sides of a connection can do.</summary>
    internal static FeatureUnit Agreements { get; } = FeatureUnits.Make("NET-22", Talk.Forget,
        new HarmonyPatchPart("NET-22", typeof(PeerJoinsPatch), "what needs the mod on both sides stays off",
            "ZRoutedRpc.AddPeer"),
        new HarmonyPatchPart("NET-22", typeof(PeerLeavesPatch), "what needs the mod on both sides stays off",
            "ZRoutedRpc.RemovePeer"),
        new ListenerPart("SecondLook", () => FeatureBook.Listen(Talk.Round), () => FeatureBook.Quit(Talk.Round)));

    /// <summary>NET-17: more time for players who are still loading.</summary>
    internal static FeatureUnit Joining { get; } = FeatureUnits.Make("NET-17", JoinGracePatch.Forget,
        new HarmonyPatchPart("NET-17", typeof(JoinGracePatch), "slow PCs can be thrown out while joining",
            "ZRpc.UpdatePing"));

    /// <summary>NET-14: messages about one object, only for players near it.</summary>
    internal static FeatureUnit Broadcast { get; } = FeatureUnits.Make("NET-14", Broadcasts.Forget,
        new HarmonyPatchPart("NET-14", typeof(BroadcastPatch), "every message goes to every player",
            "ZRoutedRpc.RouteRPC"));

    /// <summary>NET-43: who hears that an object is gone; works inside the patch of NET-14.</summary>
    internal static FeatureUnit Destroyed { get; } = FeatureUnits.Make("NET-43", DestroyedNews.Forget,
        new HarmonyPatchPart("NET-43", typeof(DestroyedNewsPatch), "every player hears of every destroyed object",
            "ZDOMan.HandleDestroyedZDO"));

    /// <summary>NET-21: the world's time.</summary>
    internal static FeatureUnit Clock { get; } = FeatureUnits.Make("NET-21", WorldClock.Forget,
        new ListenerPart("LostTime", () => FeatureBook.Listen(WorldClock.AddLost),
            () => FeatureBook.Quit(WorldClock.AddLost)),
        new HarmonyPatchPart("NET-21", typeof(ClockHeardPatch), "waves and ships can jump", "ZNet.RPC_NetTime"),
        new HarmonyPatchPart("NET-21", typeof(ClockStepPatch), "waves and ships can jump", "ZNet.UpdateNetTime"));

    /// <summary>NET-19: one join message per connection.</summary>
    internal static FeatureUnit Doors { get; } = FeatureUnits.Make("NET-19", () => { },
        new HarmonyPatchPart("NET-19", typeof(SecondJoinPatch), "a player can change his identity after joining",
            "ZNet.RPC_PeerInfo")
        {
            WorksBesideOthers = true
        });

    /// <summary>NET-16: the last data arrives before the connection is closed.</summary>
    internal static FeatureUnit Leave { get; } = FeatureUnits.Make("NET-16", () => { },
        new HarmonyPatchPart("NET-16", typeof(LastDataPatch), "the last things before a logout can get lost",
            "ZNet.StopAll"));

    /// <summary>NET-26: a player who leaves does not stop the server.</summary>
    internal static FeatureUnit Leavers { get; } = FeatureUnits.Make("NET-26", () => { },
        new HarmonyPatchPart("NET-26", typeof(ConnectionEndPatch), "the server stops for a moment when a player leaves",
            "ZSteamSocket.Close"));

    /// <summary>NET-15: a crossplay connection packs beside the game.</summary>
    internal static FeatureUnit Crossplay { get; } = FeatureUnits.Make("NET-15", () => { },
        new HarmonyPatchPart("NET-15", typeof(CrossplayPackingPatch), "crossplay connections can stop the game",
            "PlayFabZLibWorkQueue.Execute"),
        new ListenerPart("CrossplayPacking", CrossplayPacking.Begin, CrossplayPacking.End));

    /// <summary>NET-34: a known server is joined without asking whether it is a crossplay one.</summary>
    internal static FeatureUnit SteamJoins { get; } = FeatureUnits.Make("NET-34", SteamServers.Forget,
        new ListenerPart("SteamServers", () => FeatureBook.Listen(SteamServers.Round),
            () => FeatureBook.Quit(SteamServers.Round)),
        new HarmonyPatchPart("NET-34", typeof(CrossplayQuestionPatch), "every join first asks an online service",
            "ZPlayFabMatchmaking.FindHostByIp"));
}
