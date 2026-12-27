// MissingTestHooks.cs - the DrakesTestLab hooks that look for walls and floors missing beside a player who runs.

using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks that look for walls and floors missing beside a player who runs (STR-30). Twice a second:
///     how far is the nearest solid thing that this PC knows of and that does not stand there?
/// </summary>
internal static class MissingTestHooks
{
    private const float Every = 0.5f;
    private const float Reach = 96f;

    private static readonly AccessTools.FieldRef<ZDOMan, List<ZDO>[]> Sectors =
        AccessTools.FieldRefAccess<ZDOMan, List<ZDO>[]>("m_objectsBySector");

    private static readonly float[] Limits = { 8f, 16f, 32f, 64f };
    private static readonly int[] Looks = new int[Limits.Length];
    private static Coroutine _watch;
    private static float _nearest;
    private static float _nearestSeen;
    private static int _all;

    /// Begins to look; what happens behind a loading screen does not count.
    [TestHook("KyPerformanceAndNetworking.missingBegin")]
    private static bool MissingBegin()
    {
        Stop();
        _nearest = _nearestSeen = Reach;
        _all = 0;
        System.Array.Clear(Looks, 0, Looks.Length);
        _watch = ZNetScene.instance.StartCoroutine(Watch());
        ModLog.Info($"MissingTestHooks.MissingBegin: every {Every} s, up to {Reach} m");
        return _watch != null;
    }

    /// Ends it. Returns the nearest missing one in all directions and in the picture, and how often one was near.
    [TestHook("KyPerformanceAndNetworking.missingEnd")]
    private static string MissingEnd()
    {
        Stop();
        string text = $"nearest missing {_nearest:0.0} m, in the picture {_nearestSeen:0.0} m; of {_all} looks " +
                      $"within 8 m {Looks[0]}, 16 m {Looks[1]}, 32 m {Looks[2]}, 64 m {Looks[3]}";
        ModLog.Info($"MissingTestHooks.MissingEnd: {text}");
        return text;
    }

    private static void Stop()
    {
        if (_watch != null)
        {
            ZNetScene.instance.StopCoroutine(_watch);
            _watch = null;
        }
    }

    private static IEnumerator Watch()
    {
        while (true)
        {
            yield return new WaitForSecondsRealtime(Every);
            if (Player.m_localPlayer != null && !SpareTime.Loading)
            {
                LookOnce(Player.m_localPlayer.transform.position);
            }
        }
    }

    private static void LookOnce(Vector3 here)
    {
        Transform eye = Utils.GetMainCamera().transform;
        float nearest = Reach;
        SimulationDistance reach = ZNet.instance.GetSyncedSimulationDistance();
        foreach (KeyValuePair<uint, bool> zone in ZonesAroundPlayer.Of(ZoneSystem.GetZone(here), reach))
        {
            List<ZDO> all = zone.Value ? Sectors(ZDOMan.instance)[zone.Key] : null;
            foreach (ZDO record in all ?? new List<ZDO>())
            {
                bool missing = !record.Created && record.Type == ZDO.ObjectType.Solid;
                float away = missing ? Vector3.Distance(record.GetPosition(), here) : Reach;
                if (away < Reach && record.IsValid() && ZNetScene.instance.IsPrefabZDOValid(record))
                {
                    nearest = Mathf.Min(nearest, away);
                    bool seen = Vector3.Dot(eye.forward, (record.GetPosition() - eye.position).normalized) > 0.55f;
                    _nearestSeen = seen ? Mathf.Min(_nearestSeen, away) : _nearestSeen;
                }
            }
        }

        _all++;
        _nearest = Mathf.Min(_nearest, nearest);
        for (int i = 0; i < Limits.Length; i++)
        {
            Looks[i] += nearest < Limits[i] ? 1 : 0;
        }
    }
}
