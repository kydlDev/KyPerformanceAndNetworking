// DestroyedNews.cs - The server tells a destroyed object only to players who know it (NET-43).

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     The server tells a destroyed object only to players who know it (NET-43). The game tells everybody, also who is
///     at the other end of the world and never got the object.
/// </summary>
internal static class DestroyedNews
{
    private static readonly int Destroy = "DestroyZDO".GetStableHashCode();

    private static readonly AccessTools.FieldRef<ZDOMan, List<ZDOMan.ZDOPeer>> Peers =
        AccessTools.FieldRefAccess<ZDOMan, List<ZDOMan.ZDOPeer>>("m_peers");

    private static readonly WhoKnows<ZDOID> Known = new();

    /// <summary>The game is about to forget the object and who had it.</summary>
    internal static void Goes(ZDOMan man, ZDOID thing)
    {
        // an object that is not known here is told to everybody, as in the game; without NET-14 nobody reads the notes
        bool used = ZNet.instance.IsServer() && LifecycleRules.IsAttached(ConnectionUnits.Broadcast.State);
        bool notes = used && Peers(man).Count > 0 && man.GetZDO(thing) != null;
        if (notes)
        {
            Known.Note(thing, Peers(man).Where(one => Has(one, thing)).Select(one => one.m_peer.m_uid));
        }

        if (RuleLog.Due("DestroyedNews.Goes", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DestroyedNews.Goes", RuleLog.DetailSeconds, $"DestroyedNews.Goes: {thing}, notes={notes}");
        }
    }

    private static bool Has(ZDOMan.ZDOPeer peer, ZDOID thing)
    {
        return RuleLog.Decision("DestroyedNews.Has",
            peer.m_zdos.ContainsKey(thing) || peer.m_invalidSector.Contains(thing));
    }

    /// <summary>Expected outcome: true when the list was passed on here; false leaves it to the game.</summary>
    internal static bool TryPass(List<ZNetPeer> peers, ZRoutedRpc.RoutedRPCData data)
    {
        bool passes = data.m_methodHash == Destroy && Known.Count > 0 &&
                      LifecycleRules.IsAttached(ConnectionUnits.Destroyed.State);
        if (passes)
        {
            List<ZDOID> gone = Read(data);
            foreach (ZNetPeer peer in peers.Where(one => one.m_uid != data.m_senderPeerID && one.IsReady()))
            {
                List<ZDOID> heard = Known.For(peer.m_uid, gone);
                ConnectionUnits.Destroyed.Counter.Count(heard.Count > 0);
                if (heard.Count > 0)
                {
                    peer.m_rpc.Invoke("RoutedRPC", Pack(data, heard));
                }
            }

            Known.Clear();
        }

        if (RuleLog.Due("DestroyedNews.TryPass", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DestroyedNews.TryPass", RuleLog.DetailSeconds, $"DestroyedNews.TryPass: returns {passes}");
        }

        return passes;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"DestroyedNews.Forget: {Known.Count} object(s)");
        Known.Clear();
    }

    // from a copy, because the message itself may be read again
    private static List<ZDOID> Read(ZRoutedRpc.RoutedRPCData data)
    {
        ZPackage list = new ZPackage(data.m_parameters.GetArray()).ReadPackage();
        int count = list.ReadInt();
        var gone = new List<ZDOID>(count);
        for (int i = 0; i < count; i++)
        {
            gone.Add(list.ReadZDOID());
        }

        if (RuleLog.Due("DestroyedNews.Read", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DestroyedNews.Read", RuleLog.DetailSeconds, $"DestroyedNews.Read: {count} object(s)");
        }

        return gone;
    }

    // the same message with a shorter list
    private static ZPackage Pack(ZRoutedRpc.RoutedRPCData data, List<ZDOID> heard)
    {
        var list = new ZPackage();
        list.Write(heard.Count);
        heard.ForEach(list.Write);
        var own = new ZRoutedRpc.RoutedRPCData
        {
            m_msgID = data.m_msgID,
            m_senderPeerID = data.m_senderPeerID,
            m_targetPeerID = data.m_targetPeerID,
            m_targetZDO = data.m_targetZDO,
            m_methodHash = data.m_methodHash
        };
        own.m_parameters.Write(list);
        own.m_parameters.SetPos(0);
        var package = new ZPackage();
        own.Serialize(package);
        if (RuleLog.Due("DestroyedNews.Pack", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DestroyedNews.Pack", RuleLog.DetailSeconds, $"DestroyedNews.Pack: {heard.Count} " +
                                                                       $"object(s), {package.Size()}B");
        }

        return package;
    }
}
