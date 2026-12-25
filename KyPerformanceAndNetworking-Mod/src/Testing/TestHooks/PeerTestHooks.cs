// PeerTestHooks.cs - the DrakesTestLab hooks of the scenes with a second player.

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks of the scenes with a second player. The lab's virtual player joins through the game's own
///     code and has no mod, so these scenes also show that somebody without it misses nothing.
/// </summary>
internal static class PeerTestHooks
{
    private static readonly AccessTools.FieldRef<ZDOMan, List<ZDOMan.ZDOPeer>> Peers =
        AccessTools.FieldRefAccess<ZDOMan, List<ZDOMan.ZDOPeer>>("m_peers");

    /// <summary>What the game knows about the other players.</summary>
    internal static List<ZDOMan.ZDOPeer> All()
    {
        return Peers(ZDOMan.instance);
    }

    /// Gives the lab's players the view distance of a real one; they join with none at all. Returns how many.
    [TestHook("KyPerformanceAndNetworking.peersSee")]
    private static int PeersSee()
    {
        List<ZDOMan.ZDOPeer> peers = All();
        peers.ForEach(peer => peer.m_peer.m_simulationDistance = SimulationDistance.OriginalDistance);
        return peers.Count;
    }

    /// How many pieces of the scene the other players do not have in their newest state. -1 when nobody is there.
    [TestHook("KyPerformanceAndNetworking.owedToOthers")]
    private static int OwedToOthers()
    {
        List<ZDOMan.ZDOPeer> peers = All();
        List<ZDO> records = SceneTestHooks.Marked().Select(piece => piece.GetComponent<ZNetView>().GetZDO()).ToList();
        int owed = peers.Count == 0 ? -1 : peers.Sum(peer => records.Count(peer.ShouldSend));
        ModLog.Info($"PeerTestHooks.OwedToOthers: {records.Count} piece(s), {peers.Count} player(s), returns {owed}");
        return owed;
    }

    /// Hits every piece of the scene a little, so that all of their records change at once. Returns how many.
    [TestHook("KyPerformanceAndNetworking.scratchAll")]
    private static int ScratchAll()
    {
        List<WearNTear> pieces = SceneTestHooks.Marked().Select(piece => piece.GetComponent<WearNTear>())
            .Where(wear => wear != null).ToList();
        foreach (WearNTear wear in pieces)
        {
            wear.ApplyDamage(1f, null);
        }

        return pieces.Count;
    }
}
