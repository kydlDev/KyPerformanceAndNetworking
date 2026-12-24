// RecordMeeting.cs - The moment in which another PC's version of a record meets ours (NET-23, FIX-27).

using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     The moment in which another PC's version of a record meets ours (NET-23, FIX-27). The game compares one number:
///     lower or equal is ignored, higher replaces everything, the owner too. So a late message of the former owner
///     takes the object back, and two changes at the same time end with one of them lost. Here both stay.
/// </summary>
internal static class RecordMeeting
{
    private static (ZDO Record, uint Data, ushort OwnerNumber, long Owner, bool Mine, Vector3 Place, Quaternion Turn,
        bool Late)? _before;

    /// <summary>
    ///     Asked in place of the record's own number, before anything is written. Expected outcome: the number up to
    ///     which the message is ignored.
    /// </summary>
    internal static uint IgnoreUpTo(ZDO record, uint data, ushort ownerNumber)
    {
        uint known = record.DataRevision;
        bool late = LifecycleRules.IsAttached(NetworkingFeature.OldNews.State) && data > known && record.HasOwner() &&
                    RevisionRules.IsOlder(ownerNumber, record.OwnerRevision);
        bool held = ServerEdits.Holds(record);
        _before = late || held
            ? (record, known, record.OwnerRevision, record.GetOwner(), record.IsOwner(), record.GetPosition(),
                record.GetRotation(), late)
            : null;
        // the owner's version is wanted in any case while an edit is held: it can carry a change of his own
        uint limit = held && data > 0u ? data - 1u : known;
        if (RuleLog.Due("RecordMeeting.IgnoreUpTo", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordMeeting.IgnoreUpTo", RuleLog.DetailSeconds,
                $"RecordMeeting.IgnoreUpTo: theirs {data}, ours {known}, late={late}, held={held}, returns {limit}");
        }

        return limit;
    }

    /// <summary>Their version is written into the record now.</summary>
    internal static void Arrived(ZDO record)
    {
        bool ours = _before.HasValue && _before.Value.Record == record;
        if (ours)
        {
            Settle(record);
        }

        _before = null;
        if (RuleLog.Due("RecordMeeting.Arrived", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordMeeting.Arrived", RuleLog.DetailSeconds, $"RecordMeeting.Arrived: settled={ours}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"RecordMeeting.Forget: open={_before.HasValue}");
        _before = null;
    }

    private static void Settle(ZDO record)
    {
        (_, uint data, ushort ownerNumber, long owner, bool mine, Vector3 place, Quaternion turn, bool late) =
            _before.Value;
        uint theirs = record.DataRevision;
        if (late)
        {
            record.SetOwnerInternal(owner);
            record.OwnerRevision = ownerNumber;
        }

        // only the PC that moves the object knows better where it is
        if (late && mine)
        {
            record.SetPosition(place);
            record.SetRotation(turn);
        }

        uint step = ServerEdits.Holds(record) ? ServerEdits.PutBack(record) : 0u;
        step = step == 0u && (late || theirs <= data) ? 1u : step;
        if (step > 0u)
        {
            record.DataRevision = RevisionRules.Above(theirs, data, step);
            ZDOMan.instance.SetDirtySector(record);
            TellServer(record);
        }
        else
        {
            // a value put back in silence must not look like a newer version
            record.DataRevision = theirs;
        }

        NetworkingFeature.OldNews.Counter.Count(late);
        ModLog.Verbose($"RecordMeeting.Settle: {record.m_uid}, late={late}, theirs {theirs}, ours {data}, now " +
                       $"{record.DataRevision}");
    }

    private static void TellServer(ZDO record)
    {
        bool client = !ZNet.instance.IsServer();
        if (client)
        {
            ZDOMan.instance.ClientChanged(record.m_uid);
        }

        ModLog.Verbose($"RecordMeeting.TellServer: {record.m_uid}, client={client}");
    }
}
