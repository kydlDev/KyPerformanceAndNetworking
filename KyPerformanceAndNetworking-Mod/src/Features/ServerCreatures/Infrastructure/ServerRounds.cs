// ServerRounds.cs - What a server that runs creatures does in every frame (OWN-13, OWN-14, OWN-15).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using KyPerformanceAndNetworking.Features.ServerCreatures.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.ServerCreatures.Infrastructure;

/// <summary>What a server that runs creatures does in every frame (OWN-13, OWN-14, OWN-15).</summary>
internal static class ServerRounds
{
    private const float PlanSeconds = 1f;
    private const float ZoneSeconds = 0.1f;
    private static ServerHealth _health = new();
    private static float _nextPlan;
    private static float _nextZones;

    // only a server without a player of its own, and only while the look at the scene is ours (STR-01)
    private static bool Works => ZNet.instance != null && ZNet.instance.IsDedicated() && ZNetScene.instance != null &&
                                 LifecycleRules.IsAttached(ArrivalUnits.Look.State);

    internal static void Begin()
    {
        SceneLook.Instead = Look;
        CreatureErrors.Begin();
        ModLog.Verbose($"ServerRounds.Begin: works={Works}");
    }

    internal static void End()
    {
        SceneLook.Instead = null;
        CreatureErrors.End();
        ModLog.Verbose($"ServerRounds.End: {ServerOwner.Count} creature(s) were run here");
    }

    internal static void Round(float now)
    {
        CountErrors();
        if (Works && _health.See(Time.unscaledDeltaTime))
        {
            Changed();
        }

        if (Works)
        {
            ServerWord.Tell(_health.Runs, now);
        }

        if (Works && _health.Runs)
        {
            ExtraAreas.Measure(now);
            if (now >= _nextZones)
            {
                _nextZones = now + ZoneSeconds;
                ServerScene.KeepZones();
            }

            if (now >= _nextPlan)
            {
                _nextPlan = now + PlanSeconds;
                List<Vector3> players = Players();
                ServerScene.Plan(players.Concat(ExtraAreas.Places(players)));
                ServerOwner.Pass(ServerScene.Creatures);
            }
        }

        RuleLog.Decision("ServerRounds.Round", _health.Runs);
    }

    internal static void Forget()
    {
        ModLog.Verbose($"ServerRounds.Forget: broken={_health.Broken}");
        ServerOwner.Forget();
        ServerScene.Forget();
        ExtraAreas.Forget();
        ThingKinds.Forget();
        _health = new ServerHealth();
        _nextPlan = 0f;
        _nextZones = 0f;
    }

    // instead of the game's look at the scene; also when the server gave everything back, to remove the bodies
    private static bool Look()
    {
        bool ours = Works;
        if (ours)
        {
            ServerScene.Look(ZNetScene.instance);
        }

        return RuleLog.Decision("ServerRounds.Look", ours);
    }

    private static void Changed()
    {
        if (!_health.Runs)
        {
            ServerOwner.GiveAllBack();
            ServerScene.Forget();
        }

        ModLog.Info($"Creatures are run by the {(_health.Runs ? "server" : "players")} from now on: a frame of the " +
                    $"server takes {_health.Average * Units.MsPerSecond:0}ms, errors in creatures={_health.Broken}");
    }

    private static void CountErrors()
    {
        int heard = CreatureErrors.Take();
        int errors = ServerOwner.Count > 0 ? heard : 0;
        for (int i = 0; i < errors; i++)
        {
            _health.Error(Time.realtimeSinceStartupAsDouble);
        }

        RuleLog.Decision("ServerRounds.CountErrors", errors);
    }

    private static List<Vector3> Players()
    {
        return RuleLog.Decision("ServerRounds.Players", ZNet.instance.GetPeers()
            .Where(peer => peer.IsReady() && !peer.m_characterID.IsNone()).Select(peer => peer.m_refPos).ToList());
    }
}
