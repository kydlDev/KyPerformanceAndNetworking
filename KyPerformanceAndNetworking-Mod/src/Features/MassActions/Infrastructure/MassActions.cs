// MassActions.cs - Very many actions on objects in one moment are done over several frames (EXT-02).
// kydl:read-only-observer - only asks whether an object is a creature or player, to never delay it

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.MassActions.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.MassActions.Infrastructure;

/// <summary>
///     Very many actions on objects in one moment are done over several frames (EXT-02). Whatever mod or player wants
///     them, a hit, a harvest, a removal or a repair always reaches the PC that takes care of the object as the same
///     message, so this one place is enough. Nothing is left out: what does not fit into a frame waits in order.
///     Creatures and players are never delayed.
/// </summary>
internal static class MassActions
{
    private static readonly HashSet<int> Kinds =
        new(new[] { "RPC_Damage", "Hit", "RPC_Pick", "RPC_Remove", "RPC_Repair" }.Select(name =>
            name.GetStableHashCode()));

    private static readonly Action<ZRoutedRpc, ZRoutedRpc.RoutedRPCData> Send =
        AccessTools.MethodDelegate<Action<ZRoutedRpc, ZRoutedRpc.RoutedRPCData>>(
            AccessTools.Method(typeof(ZRoutedRpc), "RouteRPC"));

    private static readonly MassTurns<ZNetView, ZRoutedRpc.RoutedRPCData> Turns = new();
    private static readonly EffectTurns Effects = new();
    private static readonly Stopwatch Clock = new();
    private static int _depth;
    private static bool _late;
    private static ZRoutedRpc.RoutedRPCData _current;

    /// <summary>Is an action on an object being done right now, at once or late?</summary>
    internal static bool IsInside => _depth > 0;

    /// <summary>A message for an object. Expected outcome: false when it waits for one of the next frames.</summary>
    internal static bool Arrives(ZNetView view, ZRoutedRpc.RoutedRPCData message)
    {
        // what an action that waited causes itself is counted like any other: a rock that breaks into a deposit hits
        // all of its parts
        bool now = ReferenceEquals(message, _current) || !Kinds.Contains(message.m_methodHash) || !view.IsValid() ||
                   !view.IsOwner();
        now = now || view.TryGetComponent(out Character _) || Turns.MayNow(Time.frameCount, view);
        if (!now)
        {
            Turns.Wait(view, message);
        }

        if (RuleLog.Due("MassActions.Arrives", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MassActions.Arrives", RuleLog.DetailSeconds, $"MassActions.Arrives: {view.name}, returns " +
                                                                        $"{now}, {Turns.Count} wait");
        }

        return now;
    }

    /// <summary>One of the actions begins. One can lead to others, only the outer one is measured.</summary>
    internal static bool Begin(ZRoutedRpc.RoutedRPCData message)
    {
        bool counts = Kinds.Contains(message.m_methodHash);
        if (counts && _depth == 0)
        {
            Clock.Restart();
        }

        _depth += counts ? 1 : 0;
        if (RuleLog.Due("MassActions.Begin", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MassActions.Begin", RuleLog.DetailSeconds, $"MassActions.Begin: returns {counts}");
        }

        return counts;
    }

    internal static void End()
    {
        _depth--;
        if (_depth == 0)
        {
            Turns.Spent(Time.frameCount, Clock.Elapsed.TotalMilliseconds);
        }

        if (RuleLog.Due("MassActions.End", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MassActions.End", RuleLog.DetailSeconds, $"MassActions.End: depth {_depth}");
        }
    }

    /// <summary>May this effect be shown? Expected outcome: always, except for actions that had to wait.</summary>
    internal static bool MayShow()
    {
        bool may = !_late || Effects.MayShow(Time.frameCount, Time.unscaledTimeAsDouble);
        if (RuleLog.Due("MassActions.MayShow", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MassActions.MayShow", RuleLog.DetailSeconds, $"MassActions.MayShow: late={_late}, returns " +
                                                                        $"{may}");
        }

        return may;
    }

    internal static void Round(float now)
    {
        if (Turns.IsMass)
        {
            double budget = SpareTime.Grant(WorkPriority.High, MassTurns<ZNetView, ZRoutedRpc.RoutedRPCData>.FrameMs,
                false);
            var clock = Stopwatch.StartNew();
            int done = 0;
            do
            {
                DoNext();
                done++;
            } while (Turns.IsMass && clock.Elapsed.TotalMilliseconds < budget);

            SpareTime.Spend(clock.Elapsed.TotalMilliseconds);
            MassActionsFeature.Turns.Counter.Count(true);
            ModLog.Verbose($"MassActions.Round: {done} done, {Turns.Count} wait");
        }

        if (RuleLog.Due("MassActions.Round.Idle", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MassActions.Round.Idle", RuleLog.StatusSeconds, $"MassActions.Round: at {now:0}s, " +
                                                                           $"{Turns.Count} wait");
        }
    }

    /// <summary>The world closes or the feature is switched off: everything that waits is done now.</summary>
    internal static void Finish()
    {
        ModLog.Verbose($"MassActions.Finish: {Turns.Count} wait");
        while (Turns.IsMass && ZNetScene.instance != null)
        {
            DoNext();
        }

        Turns.Clear();
        _depth = 0;
        _late = false;
    }

    private static void DoNext()
    {
        (ZNetView view, ZRoutedRpc.RoutedRPCData message) = Turns.Next();
        bool there = view != null && view.IsValid();
        _late = true;
        _current = message;
        try
        {
            if (there && (view.IsOwner() || !view.HasOwner()))
            {
                view.HandleRoutedRPC(message);
            }
            else if (there)
            {
                // somebody else takes care of it by now
                message.m_senderPeerID = ZDOMan.GetSessionID();
                message.m_targetPeerID = view.GetZDO().GetOwner();
                Send(ZRoutedRpc.instance, message);
            }
            else
            {
                // gone, as in the game when two hits destroy the same thing
            }
        }
        catch (Exception ex)
        {
            // one broken action does not take the others with it, as when each came by itself
            ModLog.Warn($"MassActions.DoNext: {view.name} - {ex.GetType().FullName}: {ex.Message}");
        }
        finally
        {
            _late = false;
            _current = null;
        }

        if (RuleLog.Due("MassActions.DoNext", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MassActions.DoNext", RuleLog.DetailSeconds, $"MassActions.DoNext: there={there}, " +
                                                                       $"{Turns.Count} wait");
        }
    }
}
