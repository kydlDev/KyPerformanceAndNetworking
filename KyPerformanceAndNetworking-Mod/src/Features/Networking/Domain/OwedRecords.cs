// OwedRecords.cs - The records one player still has to get, kept up to date by what changed (NET-06).

using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     The records one player still has to get, kept up to date by what changed (NET-06). The game goes through every
///     record around him for every packet. Here a zone in which nothing changed is skipped, and a changed one tells
///     which records it was. A slow round over all zones proves that nothing was missed.
/// </summary>
/// <typeparam name="T">The game's object for one record.</typeparam>
internal sealed class OwedRecords<T>
    where T : class
{
    private readonly HashSet<T> _far = new(new SameObject());
    private readonly List<T> _found = new();
    private readonly ZoneLogs<T> _logs;
    private readonly HashSet<T> _near = new(new SameObject());
    private readonly Dictionary<uint, Zone> _zones = new();
    private int _checkNext;
    private List<Zone> _order = new();

    internal OwedRecords(ZoneLogs<T> logs)
    {
        _logs = logs;
        RuleLog.Verbose($"OwedRecords: made, {logs.Watched} zone(s) watched so far");
    }

    /// <summary>How many records he still has to get.</summary>
    internal int Waiting => _near.Count + _far.Count;

    internal int Zones => _zones.Count;

    /// <summary>
    ///     The zones around the player now; true = near, all of it counts; false = far, only what is seen from far
    ///     away. A zone that is new to him is looked at completely once.
    /// </summary>
    internal void Surround(IReadOnlyDictionary<uint, bool> zones)
    {
        foreach (Zone left in _order.Where(zone => !zones.TryGetValue(zone.Id, out bool near) || near != zone.Near))
        {
            _zones.Remove(left.Id);
            _logs.Unwatch(left.Id);
        }

        foreach (KeyValuePair<uint, bool> zone in zones.Where(zone => !_zones.ContainsKey(zone.Key)))
        {
            _zones[zone.Key] = new Zone { Id = zone.Key, Near = zone.Value, Log = _logs.Watch(zone.Key), Seen = -1L };
        }

        _order = _zones.Values.ToList();
        if (RuleLog.Due("OwedRecords.Surround", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OwedRecords.Surround", RuleLog.DetailSeconds, $"OwedRecords.Surround: {Zones} zone(s)");
        }
    }

    /// <summary>
    ///     Everything he still has to get. Expected outcome: exactly what a look at every record would find.
    /// </summary>
    internal void Collect(IRecordView<T> view, List<T> near, List<T> far)
    {
        int read = 0;
        foreach (Zone zone in _order)
        {
            if (zone.Seen != zone.Log.Revision)
            {
                Read(zone, view);
                read++;
            }
        }

        _near.RemoveWhere(record => !StillOwed(record, true, view));
        _far.RemoveWhere(record => !StillOwed(record, false, view));
        near.AddRange(_near);
        far.AddRange(_far);
        if (RuleLog.Due("OwedRecords.Collect", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OwedRecords.Collect", RuleLog.DetailSeconds,
                $"OwedRecords.Collect: {read} of {Zones} zone(s) changed, {_near.Count} near and {_far.Count} far " +
                $"wait");
        }
    }

    /// <summary>
    ///     The slow round: looks at the next zones completely, after a <see cref="Collect" />. Expected outcome: 0; any
    ///     other number is a fault of the change tracker, and it is repaired here.
    /// </summary>
    internal int Check(IRecordView<T> view, int zones)
    {
        int missed = 0;
        for (int i = 0; i < zones && _order.Count > 0; i++)
        {
            _checkNext = (_checkNext + 1) % _order.Count;
            Zone zone = _order[_checkNext];
            _found.Clear();
            view.Walk(zone.Id, _found);
            missed += _found.Count(record => Take(record, zone, view));
        }

        if (RuleLog.Due("OwedRecords.Check", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OwedRecords.Check", RuleLog.DetailSeconds, $"OwedRecords.Check: {zones} zone(s), missed " +
                                                                      $"{missed}");
        }

        return missed;
    }

    /// <summary>The player left.</summary>
    internal void Leave()
    {
        RuleLog.Verbose($"OwedRecords.Leave: {Zones} zone(s), {Waiting} waiting");
        foreach (Zone zone in _order)
        {
            _logs.Unwatch(zone.Id);
        }

        _zones.Clear();
        _order.Clear();
        _near.Clear();
        _far.Clear();
    }

    private void Read(Zone zone, IRecordView<T> view)
    {
        _found.Clear();
        bool covered = zone.Log.Read(zone.Seen, _found);
        if (!covered)
        {
            view.Walk(zone.Id, _found);
        }

        zone.Seen = zone.Log.Revision;
        foreach (T record in _found)
        {
            Take(record, zone, view);
        }

        if (RuleLog.Due("OwedRecords.Read", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OwedRecords.Read", RuleLog.DetailSeconds,
                $"OwedRecords.Read: zone {zone.Id}, only the changes={covered}, {_found.Count} record(s)");
        }
    }

    // expected outcome: true when it is owed and was not on the list yet
    private bool Take(T record, Zone zone, IRecordView<T> view)
    {
        bool counts = view.Owes(record) && view.ZoneOf(record) == zone.Id && (zone.Near || view.IsSeenFromFar(record));
        bool isNew = counts && (zone.Near ? _near : _far).Add(record);
        if (RuleLog.Due("OwedRecords.Take", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OwedRecords.Take", RuleLog.DetailSeconds, $"OwedRecords.Take: counts={counts}, new={isNew}");
        }

        return isNew;
    }

    private bool StillOwed(T record, bool near, IRecordView<T> view)
    {
        bool result = view.Owes(record) && _zones.TryGetValue(view.ZoneOf(record), out Zone zone) &&
                      zone.Near == near && (near || view.IsSeenFromFar(record));
        return RuleLog.Decision("OwedRecords.StillOwed", result);
    }

    private sealed class Zone
    {
        internal uint Id { get; set; }

        internal bool Near { get; set; }

        internal ZoneLog<T> Log { get; set; }

        /// <summary>The changes seen so far; -1 = never looked.</summary>
        internal long Seen { get; set; }
    }

    // the game uses its record objects again for other records, so nothing inside them may count
    private sealed class SameObject : IEqualityComparer<T>
    {
        public bool Equals(T x, T y)
        {
            return ReferenceEquals(x, y);
        }

        public int GetHashCode(T obj)
        {
            return RuntimeHelpers.GetHashCode(obj);
        }
    }
}
