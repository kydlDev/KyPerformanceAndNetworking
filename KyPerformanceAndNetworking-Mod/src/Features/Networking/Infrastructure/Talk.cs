// Talk.cs - Our own messages between two sides that both have the mod (NET-22, NET-19).

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     Our own messages between two sides that both have the mod (NET-22, NET-19). There is one message name for all of
///     them. The first says what a side can do; the game itself passes over a name it does not know, so a side without
///     the mod notices nothing. Everything after that goes only to a side that has answered.
/// </summary>
internal static class Talk
{
    private const string Name = "KyPAN";
    private const int Hello = 0;
    private const float AskEvery = 1f;

    private static readonly Dictionary<string, (Func<bool> Works, Action<ZNetPeer, ZPackage> Take)> Offers = new();
    private static readonly Dictionary<int, string> Names = new();
    private static readonly HashSet<string> Data = new();
    private static readonly Agreement<ZRpc> Sides = new();
    private static readonly MessageGuard<ZRpc> Guard = new();
    private static float _nextLook;

    /// <summary>A feature can do something that needs the other side too.</summary>
    internal static void Offer(string ability, Func<bool> works, Action<ZNetPeer, ZPackage> take)
    {
        Offers[ability] = (works, take);
        Names[ability.GetStableHashCode()] = ability;
        ModLog.Verbose($"Talk.Offer: {ability}, now {Offers.Count}");
    }

    /// <summary>
    ///     Its messages carry the game's own data: what is still on its way when the feature is switched off here must
    ///     be taken, otherwise it is missing.
    /// </summary>
    internal static void AlwaysTake(string ability)
    {
        Data.Add(ability);
        ModLog.Verbose($"Talk.AlwaysTake: {ability}, now {Data.Count}");
    }

    /// <summary>Do both sides have it, and does it work on both?</summary>
    internal static bool Has(ZNetPeer peer, string ability)
    {
        return RuleLog.Decision("Talk.Has", peer != null && Sides.Both(peer.m_rpc, ability));
    }

    internal static void Send(ZNetPeer peer, string ability, Action<ZPackage> write)
    {
        var package = new ZPackage();
        package.Write(ability.GetStableHashCode());
        write(package);
        peer.m_rpc.Invoke(Name, package);
        if (RuleLog.Due("Talk.Send", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Talk.Send", RuleLog.DetailSeconds,
                $"Talk.Send: {ability} to {peer.m_playerName}, {package.Size()} bytes");
        }
    }

    /// <summary>
    ///     On the fast lane of Steam: it may get lost, and it never waits. The other side reads it like any message.
    ///     Expected outcome: false when Steam did not take it.
    /// </summary>
    internal static bool SendFast(ZNetPeer peer, string ability, Action<ZPackage> write)
    {
        var package = new ZPackage();
        package.Write(ability.GetStableHashCode());
        write(package);
        var call = new ZPackage();
        call.Write(Name.GetStableHashCode());
        call.Write(package);
        bool sent = SteamCalls.SendFast(SteamLine.Of(peer.m_socket), call.GetArray());
        if (RuleLog.Due("Talk.SendFast", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Talk.SendFast", RuleLog.DetailSeconds,
                $"Talk.SendFast: {ability} to {peer.m_playerName}, {call.Size()} bytes, sent={sent}");
        }

        return sent;
    }

    /// <summary>For players who were here before the feature was switched on.</summary>
    internal static void Begin()
    {
        var peers = ZNet.instance.GetPeers().Where(peer => peer.IsReady()).ToList();
        ModLog.Verbose($"Talk.Begin: {peers.Count} connection(s)");
        Sides.OwnIs(Working());
        peers.ForEach(Joined);
    }

    /// <summary>The game accepted the connection, on either side.</summary>
    internal static void Joined(ZNetPeer peer)
    {
        peer.m_rpc.Register<ZPackage>(Name, (_, package) => Receive(peer, package));
        Sides.OwnIs(Working());
        SayHello(peer.m_rpc, Sides.Own);
        ModLog.Verbose($"Talk.Joined: {peer.m_playerName}, told {Sides.Own.Count} abilities");
    }

    internal static void Left(ZNetPeer peer)
    {
        ModLog.Verbose($"Talk.Left: {peer.m_playerName}");
        Sides.Left(peer.m_rpc);
        Guard.Left(peer.m_rpc);
    }

    /// <summary>Once a second: a feature was switched on or off, or failed, so the others are told.</summary>
    internal static void Round(float now)
    {
        if (now >= _nextLook)
        {
            _nextLook = now + AskEvery;
            if (Sides.OwnIs(Working()))
            {
                ZNet.instance.GetPeers().Where(peer => peer.IsReady()).ToList()
                    .ForEach(peer => SayHello(peer.m_rpc, Sides.Own));
            }
        }

        if (RuleLog.Due("Talk.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Talk.Round", RuleLog.DetailSeconds, $"Talk.Round: {Sides.Known.Count} side(s) with the mod");
        }
    }

    /// <summary>The feature is switched off, or the world ends: the others stop using anything.</summary>
    internal static void Forget()
    {
        var known = Sides.Known.Where(side => ZNet.instance != null && side.IsConnected()).ToList();
        ModLog.Verbose($"Talk.Forget: tells {known.Count} side(s)");
        known.ForEach(side => SayHello(side, Array.Empty<string>()));
        Sides.Clear();
        _nextLook = 0f;
    }

    private static IEnumerable<string> Working()
    {
        if (RuleLog.Due("Talk.Working", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Talk.Working", RuleLog.DetailSeconds, $"Talk.Working: {Offers.Count} offer(s)");
        }

        return Offers.Where(offer => offer.Value.Works()).Select(offer => offer.Key);
    }

    private static void SayHello(ZRpc side, IReadOnlyCollection<string> abilities)
    {
        var package = new ZPackage();
        package.Write(Hello);
        package.Write(Agreement<ZRpc>.Form);
        package.Write(abilities.Count);
        foreach (string ability in abilities)
        {
            package.Write(ability);
        }

        side.Invoke(Name, package);
        ModLog.Verbose($"Talk.SayHello: {string.Join(", ", abilities)}");
    }

    // a broken message is dropped and counted, whoever it is from
    private static void Receive(ZNetPeer peer, ZPackage package)
    {
        bool read = false;
        try
        {
            if (Guard.Allows(peer.m_rpc, package.Size(), Time.realtimeSinceStartupAsDouble))
            {
                read = Read(peer, package);
            }
        }
        catch (Exception ex)
        {
            ModLog.Verbose($"Talk.Receive: a broken message from {peer.m_playerName} - {ex.GetType().FullName}: " +
                           $"{ex.Message}");
        }

        NetworkingFeature.Agreements.Counter.Count(read);
        if (RuleLog.Due("Talk.Receive", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Talk.Receive", RuleLog.DetailSeconds, $"Talk.Receive: read={read}");
        }
    }

    private static bool Read(ZNetPeer peer, ZPackage package)
    {
        int kind = package.ReadInt();
        bool known = kind == Hello || (Names.TryGetValue(kind, out string ability) &&
                                       (Has(peer, ability) || Data.Contains(ability)));
        if (kind == Hello)
        {
            ReadHello(peer, package);
        }
        else if (known)
        {
            Offers[Names[kind]].Take(peer, package);
        }
        else
        {
            // somebody with a newer version talks about something this one does not know
        }

        if (RuleLog.Due("Talk.Read", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Talk.Read", RuleLog.DetailSeconds, $"Talk.Read: kind {kind}, returns {known}");
        }

        return known;
    }

    private static void ReadHello(ZNetPeer peer, ZPackage package)
    {
        int form = package.ReadInt();
        int count = form == Agreement<ZRpc>.Form ? package.ReadInt() : 0;
        if (count is < 0 or > Agreement<ZRpc>.MostNames)
        {
            ModLog.Verbose($"Talk.ReadHello: {count} names are not from us");
            count = 0;
        }

        var abilities = Enumerable.Range(0, count).Select(_ => package.ReadString()).ToList();
        if (Sides.Heard(peer.m_rpc, form, abilities))
        {
            // the server speaks as soon as the game accepts a player; his PC listens only when its world has begun, so
            // it never knew that the server has the mod (found 2026-12-27)
            SayHello(peer.m_rpc, Sides.Own);
        }

        ModLog.Info($"{peer.m_playerName} has this mod too, both can: " +
                    string.Join(", ", abilities.Where(ability => Has(peer, ability)).DefaultIfEmpty("nothing " +
                        "special")));
    }
}
