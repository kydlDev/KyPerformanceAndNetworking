// DistantPlayers.cs - Very far players are only drawn, without an object (CRW-10, CRW-11).

// kydl:read-only-observer - only players, and only their picture on this PC.

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Figures.Domain;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KyPerformanceAndNetworking.Features.Figures.Infrastructure;

/// <summary>
///     Very far players are only drawn, without an object (CRW-10, CRW-11). How somebody looks is learned while he is
///     nearer; who was never seen gets an object as in the game. The figure stands where his record says.
/// </summary>
internal static class DistantPlayers
{
    private const float LookSeconds = 0.5f;
    private const int MostChanges = 3;
    private const float JumpMetres = 30f;

    private static readonly int[] Clothes =
    {
        ZDOVars.s_modelIndex, ZDOVars.s_helmetItem, ZDOVars.s_chestItem, ZDOVars.s_legItem, ZDOVars.s_shoulderItem,
        ZDOVars.s_utilityItem, ZDOVars.s_hairItem, ZDOVars.s_beardItem, ZDOVars.s_rightItem, ZDOVars.s_leftItem,
        ZDOVars.s_rightBackItem, ZDOVars.s_leftBackItem
    };

    private static readonly AccessTools.FieldRef<ZNetScene, Dictionary<ZDO, ZNetView>> Instances =
        AccessTools.FieldRefAccess<ZNetScene, Dictionary<ZDO, ZNetView>>("m_instances");

    private static readonly Dictionary<int, (PoseSet Set, FigureLook Look)> Looks = new();
    private static readonly Dictionary<ZDOID, Figure> Known = new();
    private static Func<ZDO, bool> _before;
    private static float _next;

    internal static string Text => $"{Known.Count} player(s) without an object, {Looks.Count} look(s) known";

    internal static void Begin()
    {
        ReadyFigures.Dressed += Learn;
        ReadyFigures.More += Draw;
        _before = SceneBook.Waits;
        SceneBook.Waits = Waits;
        ModLog.Verbose($"DistantPlayers.Begin: others wait too={_before != null}");
    }

    internal static void End()
    {
        ReadyFigures.Dressed -= Learn;
        ReadyFigures.More -= Draw;
        SceneBook.Waits = SceneBook.Waits == Waits ? _before : SceneBook.Waits;
        RuleLog.Verbose($"DistantPlayers.End: another one waits={SceneBook.Waits != null}");
        Forget();
    }

    internal static void Round(float now)
    {
        if (now >= _next && ZNetScene.instance != null)
        {
            _next = now + LookSeconds;
            GiveBack();
            TakeAway();
        }

        DistantPlayersFeature.Far.Counter.Count(Known.Count > 0);
        if (RuleLog.Due("DistantPlayers.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DistantPlayers.Round", RuleLog.DetailSeconds, $"DistantPlayers.Round: {Text}");
        }
    }

    /// <summary>All of them get their object again.</summary>
    internal static void Forget()
    {
        ModLog.Verbose($"DistantPlayers.Forget: {Text}");
        var all = Known.Values.Select(one => one.Record).Where(one => one.IsValid()).ToList();
        Known.Clear();
        Looks.Clear();
        all.ForEach(SceneBook.Again);
        _next = 0f;
    }

    // the scene asks before it makes an object
    private static bool Waits(ZDO record)
    {
        bool waits = record.IsValid() && IsPlayer(record) && !record.IsOwner() && Keeps(record);
        return RuleLog.Decision("DistantPlayers.Waits", waits || _before?.Invoke(record) == true);
    }

    private static bool Keeps(ZDO record)
    {
        bool known = Looks.TryGetValue(ClothesOf(record), out (PoseSet Set, FigureLook Look) look) && IsWhole(look.Set);
        bool keeps = DistantRules.IsDistant(Known.ContainsKey(record.m_uid), Metres(record), known);
        if (keeps && !Known.ContainsKey(record.m_uid))
        {
            var figure = new Figure { Record = record };
            figure.Place = record.GetPosition();
            figure.Turn = record.GetRotation();
            Known[record.m_uid] = figure;
        }

        return RuleLog.Decision("DistantPlayers.Keeps", keeps);
    }

    // who comes near, or puts on something nobody has seen, gets his object
    private static void GiveBack()
    {
        foreach (ZDOID id in Known.Keys.ToList())
        {
            ZDO record = Known[id].Record;
            bool gone = !record.IsValid() || record.m_uid != id;
            if (gone || !Keeps(record))
            {
                Known.Remove(id);
                if (!gone)
                {
                    SceneBook.Again(record);
                }
            }
        }

        RuleLog.Decision("DistantPlayers.GiveBack", Known.Count);
    }

    private static void TakeAway()
    {
        var all = Player.GetAllPlayers().Where(one => one != null && one != Player.m_localPlayer)
            .Select(one => one.GetComponent<ZNetView>()).Where(one => one != null && one.IsValid() && !one.IsOwner())
            .Where(one => !one.GetComponent<Player>().IsAttached() && Keeps(one.GetZDO())).Take(MostChanges).ToList();
        foreach (ZNetView view in all)
        {
            ZDO record = view.GetZDO();
            view.ResetZDO();
            Object.Destroy(view.gameObject);
            Instances(ZNetScene.instance).Remove(record);
        }

        RuleLog.Decision("DistantPlayers.TakeAway", all.Count);
    }

    private static void Learn(GameObject figure, PoseSet set, FigureLook look)
    {
        bool player = figure.GetComponent<Player>() != null && figure.TryGetComponent(out ZNetView view) &&
                      view.IsValid();
        if (player)
        {
            Looks[ClothesOf(figure.GetComponent<ZNetView>().GetZDO())] = (set, look);
        }

        RuleLog.Decision("DistantPlayers.Learn", player);
    }

    private static void Draw(CopyDraw copies)
    {
        foreach (Figure one in Known.Values.Where(one => one.Record.IsValid()))
        {
            Vector3 to = one.Record.GetPosition();
            Vector3 speed = one.Record.GetVec3(ZDOVars.s_bodyVelHash, Vector3.zero);
            float metres = Vector3.Distance(one.Place, to);
            one.Place = metres > JumpMetres ? to : Vector3.Lerp(one.Place, to, Time.deltaTime * 5f);
            one.Turn = Quaternion.Slerp(one.Turn, one.Record.GetRotation(), Time.deltaTime * 5f);
            int gait = (int)PoseRules.Of(Vector3.ProjectOnPlane(speed, Vector3.up).magnitude);
            if (Looks.TryGetValue(ClothesOf(one.Record), out (PoseSet Set, FigureLook Look) look) &&
                look.Set.IsWhole(gait))
            {
                one.Phase += Time.deltaTime / Mathf.Max(0.1f, look.Set.Seconds(gait));
                copies.Add(look.Set.Of(gait, PoseRules.At(one.Phase)), look.Look,
                    Matrix4x4.TRS(one.Place, one.Turn, Vector3.one));
            }
        }

        RuleLog.Decision("DistantPlayers.Draw", Known.Count);
    }

    private static bool IsWhole(PoseSet set)
    {
        return RuleLog.Decision("DistantPlayers.IsWhole",
            set.IsWhole((int)Gait.Stands) && set.IsWhole((int)Gait.Walks) && set.IsWhole((int)Gait.Runs));
    }

    private static bool IsPlayer(ZDO record)
    {
        return RuleLog.Decision("DistantPlayers.IsPlayer",
            Game.instance != null && record.GetPrefab() == Game.instance.m_playerPrefab.name.GetStableHashCode());
    }

    private static float Metres(ZDO record)
    {
        return RuleLog.Decision("DistantPlayers.Metres",
            Vector3.Distance(record.GetPosition(), ZNet.instance.GetReferencePosition()));
    }

    private static int ClothesOf(ZDO record)
    {
        return RuleLog.Decision("DistantPlayers.ClothesOf",
            Clothes.Aggregate(17, (sum, one) => unchecked(sum * 31 + record.GetInt(one))));
    }

    private sealed class Figure
    {
        internal double Phase;
        internal Vector3 Place;
        internal ZDO Record;
        internal Quaternion Turn;
    }
}
