// KindZones.cs - In which zones are objects of one kind? (NET-37)

using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     In which zones are objects of one kind (NET-37)? It learns from the first search of the game, which goes through
///     the whole world, and hears of every object that appears or moves from then on. A zone too many costs a look, a
///     zone too few would lose an object, so zones are only taken out when a search found nothing there.
/// </summary>
internal sealed class KindZones
{
    /// <summary>More kinds than this nobody asks for again and again.</summary>
    internal const int MostKinds = 256;

    private readonly Dictionary<int, Kind> _kinds = new();
    private readonly HashSet<int> _refused = new();

    /// <summary>How many kinds somebody asked for.</summary>
    internal int Count => _kinds.Count;

    /// <summary>An object of this kind is in this zone since now.</summary>
    internal void Note(int kind, uint zone)
    {
        bool asked = _kinds.TryGetValue(kind, out Kind known);
        if (asked)
        {
            known.Zones.Add(zone);
        }

        if (RuleLog.Due("KindZones.Note", RuleLog.DetailSeconds))
        {
            RuleLog.Every("KindZones.Note", RuleLog.DetailSeconds, $"KindZones.Note: {kind} in {zone}, asked={asked}");
        }
    }

    /// <summary>Does it know every zone of this kind?</summary>
    internal bool Knows(int kind)
    {
        return RuleLog.Decision("KindZones.Knows", _kinds.TryGetValue(kind, out Kind known) && known.Complete);
    }

    /// <summary>
    ///     The game is about to go on with a search through the world. Expected outcome: true while this is the search
    ///     that is learned from, without a gap.
    /// </summary>
    /// <param name="kind">What is searched.</param>
    /// <param name="search">The list the search fills: it tells one search from another.</param>
    /// <param name="from">The zone it goes on with.</param>
    internal bool Follows(int kind, object search, int from)
    {
        if (!_kinds.ContainsKey(kind) && from == 0 && _kinds.Count < MostKinds && !_refused.Contains(kind))
        {
            _kinds[kind] = new Kind();
        }

        bool follows = false;
        if (_kinds.TryGetValue(kind, out Kind known) && !known.Complete)
        {
            if (from == 0)
            {
                (known.Search, known.Next) = (search, 0);
            }

            follows = ReferenceEquals(known.Search, search) && known.Next == from;
        }

        return RuleLog.Decision("KindZones.Follows", follows);
    }

    /// <summary>The search it follows has come so far.</summary>
    /// <param name="kind">What is searched.</param>
    /// <param name="next">The zone it goes on with the next time.</param>
    /// <param name="end">Was that the last zone of the world?</param>
    internal void Learned(int kind, int next, bool end)
    {
        if (_kinds.TryGetValue(kind, out Kind known))
        {
            known.Next = next;
            known.Complete = end;
            known.Search = end ? null : known.Search;
        }

        RuleLog.Verbose($"KindZones.Learned: {kind} up to {next}, {known?.Zones.Count ?? 0} zone(s), complete={end}");
    }

    /// <summary>The next zones of this kind in the order of the world.</summary>
    internal IReadOnlyList<uint> From(int kind, int from, int most)
    {
        List<uint> zones = _kinds.TryGetValue(kind, out Kind known)
            ? known.Zones.Where(zone => zone >= from).OrderBy(zone => zone).Take(most).ToList()
            : new List<uint>();
        return RuleLog.Decision("KindZones.From", zones);
    }

    /// <summary>A search found nothing of this kind there.</summary>
    internal void Empty(int kind, uint zone)
    {
        bool removed = _kinds.TryGetValue(kind, out Kind known) && known.Zones.Remove(zone);
        if (RuleLog.Due("KindZones.Empty", RuleLog.DetailSeconds))
        {
            RuleLog.Every("KindZones.Empty", RuleLog.DetailSeconds, $"KindZones.Empty: {zone}, removed={removed}");
        }
    }

    /// <summary>Is this kind known to be in this zone?</summary>
    internal bool Has(int kind, uint zone)
    {
        bool has = _kinds.TryGetValue(kind, out Kind known) && known.Zones.Contains(zone);
        return RuleLog.Decision("KindZones.Has", has);
    }

    /// <summary>It was wrong once: the game searches this kind by itself from now on.</summary>
    internal void Refuse(int kind)
    {
        _kinds.Remove(kind);
        _refused.Add(kind);
        RuleLog.Verbose($"KindZones.Refuse: {kind}, {_refused.Count} left to the game");
    }

    internal void Clear()
    {
        RuleLog.Verbose($"KindZones.Clear: {Count} kind(s)");
        _kinds.Clear();
        _refused.Clear();
    }

    private sealed class Kind
    {
        internal HashSet<uint> Zones { get; } = new();

        internal bool Complete { get; set; }

        internal int Next { get; set; }

        internal object Search { get; set; }
    }
}
