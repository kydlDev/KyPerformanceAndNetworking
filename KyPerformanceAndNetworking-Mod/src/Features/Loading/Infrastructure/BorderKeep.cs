// BorderKeep.cs - Things that never move stay for a while after they went out of reach (STR-04).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     Things that never move stay for a while after they went out of reach (STR-04). Creatures, items and everything
///     else that can move goes at once: the server tells nothing more about it, so it would stand there like a statue.
///     When something that is kept is destroyed elsewhere, the game removes it like any other object.
/// </summary>
// kydl:read-only-observer - it asks whether a prefab is a creature, to leave it to the game.
internal static class BorderKeep
{
    private static readonly Dictionary<int, bool> Still = new();

    // by number: a list of the things themselves kept them and their neighbours in memory (SAV-16)
    private static readonly Dictionary<int, (float Since, Vector3 Player, int Run)> Out = new();
    private static float _cleanedAt;
    private static Vector3 _player;
    private static int _run;

    internal static int Kept { get; private set; }

    /// <summary>A new look at everything begins.</summary>
    internal static void NextRun()
    {
        _run++;
        _player = ZNet.instance.GetReferencePosition();
        bool due = KeepList.IsDue(Out.Count, Kept, Time.time - _cleanedAt);
        Kept = 0;
        if (due)
        {
            Out.Where(one => one.Value.Run < _run - 1).Select(one => one.Key).ToList()
                .ForEach(number => Out.Remove(number));
            _cleanedAt = Time.time;
        }

        if (RuleLog.Due("BorderKeep.NextRun", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BorderKeep.NextRun", RuleLog.DetailSeconds, $"BorderKeep.NextRun: run {_run}, {Out.Count} " +
                                                                       $"known");
        }
    }

    /// <summary>The object is out of reach now. Expected outcome: true when it stays for the moment.</summary>
    internal static bool Keeps(ZNetView view, bool loading)
    {
        ZDO record = view.GetZDO();
        bool still = record.Persistent && IsStill(record.GetPrefab(), view);
        (float since, Vector3 player) = still ? WentOut(view) : (0f, _player);
        bool keeps = KeepRules.Keeps(still, Time.time - since, Utils.DistanceXZ(player, _player), Kept, loading);
        Kept += keeps ? 1 : 0;
        LoadingFeature.Borders.Counter.Count(keeps);
        if (RuleLog.Due("BorderKeep.Keeps", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BorderKeep.Keeps", RuleLog.DetailSeconds, $"BorderKeep.Keeps: {view.name}, still={still}, " +
                                                                     $"returns {keeps}");
        }

        return keeps;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"BorderKeep.Forget: {Out.Count} object(s), {Still.Count} prefab(s)");
        Out.Clear();
        Still.Clear();
        _cleanedAt = 0f;
        Kept = 0;
    }

    // when, and where the player was then; what was in reach in the last run goes out now
    private static (float Since, Vector3 Player) WentOut(ZNetView view)
    {
        int number = view.GetInstanceID();
        bool known = Out.TryGetValue(number, out (float Since, Vector3 Player, int Run) last) && last.Run >= _run - 1;
        (float Since, Vector3 Player) result = known ? (last.Since, last.Player) : (Time.time, _player);
        Out[number] = (result.Since, result.Player, _run);
        if (RuleLog.Due("BorderKeep.WentOut", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BorderKeep.WentOut", RuleLog.DetailSeconds, $"BorderKeep.WentOut: {view.name}, out for " +
                                                                       $"{Time.time - result.Since:0.0}s");
        }

        return result;
    }

    private static bool IsStill(int prefab, ZNetView view)
    {
        if (!Still.TryGetValue(prefab, out bool still))
        {
            still = view.GetComponent<ZSyncTransform>() == null && view.GetComponent<Character>() == null &&
                    view.GetComponentInChildren<Rigidbody>(true) == null;
            Still[prefab] = still;
            ModLog.Verbose($"BorderKeep.IsStill: {view.name} -> {still}");
        }

        if (RuleLog.Due("BorderKeep.IsStill", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BorderKeep.IsStill", RuleLog.DetailSeconds, $"BorderKeep.IsStill: {prefab}, returns " +
                                                                       $"{still}");
        }

        return still;
    }
}
