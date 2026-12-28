// UnusedThings.cs - The hourly cleanup waits for a moment when nobody notices it (SAV-11).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Memory.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Memory.Infrastructure;

/// <summary>The hourly cleanup waits for a moment when nobody notices it (SAV-11).</summary>
internal static class UnusedThings
{
    private const float LookEvery = 0.5f;

    private static readonly AccessTools.FieldRef<Game, DateTime> LastCleanup =
        AccessTools.FieldRefAccess<Game, DateTime>("m_lastCollectResources");

    private static DateTime _cleanedBefore;
    private static float? _due;
    private static float _emptySince;
    private static float _menuSince;
    private static float _nextLook;

    /// <summary>The game's hour is over.</summary>
    internal static void Wait()
    {
        if (_due == null)
        {
            _due = Time.realtimeSinceStartup;
            _cleanedBefore = LastCleanup(Game.instance);
        }

        ModLog.Info($"The hourly cleanup of unused things is due since {Time.realtimeSinceStartup - _due:0} s. It " +
                    $"runs at the next loading screen, in the menu, or when nobody is on the server.");
    }

    internal static void Round(float now)
    {
        if (now >= _nextLook)
        {
            _nextLook = now + LookEvery;
            bool empty = ZNet.instance.IsDedicated() && ZNet.instance.GetPeers().Count == 0;
            _emptySince = empty ? _emptySince : now;
            _menuSince = Menu.IsVisible() ? _menuSince : now;
            Look(now);
        }

        if (RuleLog.Due("UnusedThings.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("UnusedThings.Round", RuleLog.DetailSeconds, $"UnusedThings.Round: at {now:0}s, due={_due}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"UnusedThings.Forget: due={_due}");
        _due = null;
        _nextLook = 0f;
    }

    private static void Look(float now)
    {
        // sleeping, dying or the pause menu may have done it in the meantime
        if (_due != null && LastCleanup(Game.instance) != _cleanedBefore)
        {
            _due = null;
        }

        bool runs = _due != null && UnloadRules.Runs(Time.realtimeSinceStartup - _due.Value, SpareTime.Loading,
            now - _menuSince, now - _emptySince, FreeMemory.Megabytes(),
            ZNet.instance.IsDedicated());
        if (runs)
        {
            _due = null;
            Game.instance.CollectResources();
        }

        MemoryFeature.Unloading.Counter.Count(runs);
        if (RuleLog.Due("UnusedThings.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("UnusedThings.Look", RuleLog.DetailSeconds, $"UnusedThings.Look: due={_due}, runs={runs}");
        }
    }
}
