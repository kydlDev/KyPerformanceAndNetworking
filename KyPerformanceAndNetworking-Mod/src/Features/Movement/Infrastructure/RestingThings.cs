// RestingThings.cs - Things of other players that stand still are left alone (SIM-06).

// kydl:read-only-observer - it leaves out the game's own step when that would move nothing; it moves nothing itself.

using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Movement.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Movement.Infrastructure;

/// <summary>
///     Things of other players that stand still are left alone (SIM-06). The game reads several values of each one's
///     record 50 times a second and compares them with where it is. It wakes in the same step in which its record, its
///     owner or its place changes, or something pushes it.
/// </summary>
internal static class RestingThings
{
    private const int MostThings = 50000;
    private static readonly Dictionary<int, RestState> States = new();

    /// <summary>Expected outcome: true when the game's step would do nothing.</summary>
    internal static bool Rests(ZSyncTransform thing, ZNetView view, Rigidbody body, bool kinematic)
    {
        ZDO record = view.IsValid() ? view.GetZDO() : null;
        bool rests = false;
        if (record != null && !record.IsOwner() && States.TryGetValue(thing.GetInstanceID(), out RestState state) &&
            state.MayBeStill(record.DataRevision, record.OwnerRevision))
        {
            (Vector3 place, Quaternion turn) = Where(thing);
            rests = state.IsStill(record.DataRevision, record.OwnerRevision, (place.x, place.y, place.z),
                (turn.x, turn.y, turn.z, turn.w)) && (body == null || kinematic || body.IsSleeping());
        }

        MovementFeature.Resting.Counter.Count(!rests);
        if (RuleLog.Due("RestingThings.Rests", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RestingThings.Rests", RuleLog.DetailSeconds, $"RestingThings.Rests: {thing.name}, returns " +
                                                                        $"{rests}");
        }

        return rests;
    }

    /// <summary>The game has done its step.</summary>
    internal static void Note(ZSyncTransform thing, ZNetView view, bool kinematic, float guessed)
    {
        ZDO record = view.IsValid() ? view.GetZDO() : null;
        if (record != null && !record.IsOwner())
        {
            int id = thing.GetInstanceID();
            if (!States.TryGetValue(id, out RestState state))
            {
                Limit();
                States[id] = state = new RestState();
            }

            // what stands on a ship or hangs on a figure moves without any news in its own record
            bool hangs = thing.m_characterParentSync &&
                         !record.GetConnectionZDOID(ZDOExtraData.ConnectionType.SyncTransform).IsNone();
            bool done = !hangs && (kinematic || !record.HasOwner() || guessed >= RestState.GuessSeconds);
            (Vector3 place, Quaternion turn) = Where(thing);
            state.Note(record.DataRevision, record.OwnerRevision, (place.x, place.y, place.z),
                (turn.x, turn.y, turn.z, turn.w), Time.frameCount, done);
        }

        if (RuleLog.Due("RestingThings.Note", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RestingThings.Note", RuleLog.DetailSeconds, $"RestingThings.Note: {thing.name}, guessed " +
                                                                       $"{guessed:0.0}s, {States.Count} thing(s)");
        }
    }

    /// <summary>Check mode: the game did its step although we would have left it out.</summary>
    internal static void Compare(ZSyncTransform thing, Vector3 before)
    {
        Vector3 after = thing.transform.position;
        MovementFeature.Resting.Compare(after.Equals(before), $"{thing.name} moved from {before} to {after}");
        if (RuleLog.Due("RestingThings.Compare", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RestingThings.Compare", RuleLog.DetailSeconds, $"RestingThings.Compare: {thing.name} at " +
                                                                          $"{after}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"RestingThings.Forget: {States.Count} thing(s)");
        States.Clear();
    }

    private static (Vector3 Place, Quaternion Turn) Where(ZSyncTransform thing)
    {
        thing.transform.GetPositionAndRotation(out Vector3 place, out Quaternion turn);
        if (RuleLog.Due("RestingThings.Where", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RestingThings.Where", RuleLog.DetailSeconds, $"RestingThings.Where: {thing.name} at " +
                                                                        $"{place}");
        }

        return (place, turn);
    }

    // things that are gone leave their entry behind: the table starts again before it grows without end
    private static void Limit()
    {
        if (States.Count >= MostThings)
        {
            States.Clear();
        }

        if (RuleLog.Due("RestingThings.Limit", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RestingThings.Limit", RuleLog.DetailSeconds, $"RestingThings.Limit: {States.Count} " +
                                                                        $"thing(s)");
        }
    }
}
