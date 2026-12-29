// ServerWord.cs - The server tells players with the mod that it runs creatures, and they leave them to it (OWN-17).

// kydl:read-only-observer - it only keeps a creature with the server that runs it.

using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using KyPerformanceAndNetworking.Features.ServerCreatures.Domain;
using KyPerformanceAndNetworking.Integrations.Harmony;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.ServerCreatures.Infrastructure;

/// <summary>
///     The server tells players with the mod that it runs creatures, and they leave them to it (OWN-17). The game takes
///     no wild creature by itself, but another mod may. When the message stops, everything is as in the game.
/// </summary>
internal static class ServerWord
{
    internal const string Ability = "server-1";

    private static readonly Lease Word = new();
    private static float _next;
    private static bool _told;

    /// <summary>OWN-17: does nothing before a server says that it runs creatures.</summary>
    internal static FeatureUnit Told { get; } = FeatureUnits.Make("OWN-17", Forget,
        new HarmonyPatchPart("OWN-17", typeof(ServerKeepsPatch), "a creature that the server runs can be taken from it",
            "ZNetView.ClaimOwnership"));

    /// <summary>On the server: every five seconds, and once more when it stops.</summary>
    internal static void Tell(bool runs, float now)
    {
        bool due = runs != _told || (runs && now >= _next);
        if (due)
        {
            _told = runs;
            _next = now + (float)Lease.EverySeconds;
            foreach (ZNetPeer peer in ZNet.instance.GetPeers().Where(one => one.IsReady() && Talk.Has(one, Ability)))
            {
                Talk.Send(peer, Ability, package => package.Write(runs));
            }
        }

        RuleLog.Decision("ServerWord.Tell", due);
    }

    /// <summary>On the PC of a player.</summary>
    internal static void Take(ZNetPeer peer, ZPackage package)
    {
        bool runs = package.ReadBool();
        Word.Heard(runs, Time.realtimeSinceStartupAsDouble);
        RuleLog.Verbose($"ServerWord.Take: runs={runs}");
    }

    /// <summary>Somebody on this PC wants to take the thing. Expected outcome: true when the server keeps it.</summary>
    internal static bool Keeps(ZDO thing)
    {
        ZNetPeer server = ZNet.instance == null || ZNet.instance.IsServer() ? null : ZNet.instance.GetServerPeer();
        bool his = server != null && thing != null && thing.GetOwner() == server.m_uid &&
                   Word.Counts(Time.realtimeSinceStartupAsDouble);
        bool keeps = his && ThingKinds.Of(thing.GetPrefab()) == ThingKind.Creature && !thing.GetBool(ZDOVars.s_tamed);
        Told.Counter.Count(keeps);
        return RuleLog.Decision("ServerWord.Keeps", keeps);
    }

    internal static void Forget()
    {
        RuleLog.Verbose($"ServerWord.Forget: told={_told}");
        Word.Heard(false, 0d);
        _told = false;
        _next = 0f;
    }
}
