// RecordBlock.cs - One far block of buildings that is drawn before its pieces exist (REN-36).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>One far block of buildings that is drawn before its pieces exist (REN-36).</summary>
internal sealed class RecordBlock
{
    private readonly List<ZDO> _later = new();
    private readonly HashSet<ZDO> _records = new(new SameRecord());
    private readonly HashSet<ZDO> _singles = new(new SameRecord());
    private BlockDetail _detail;
    private BlockModel _model;
    private BlockModel _next;
    private long _stamp;
    private long _stampShown;

    internal RecordBlock((int X, int Y, int Z) place)
    {
        Place = place;
        ModLog.Verbose($"RecordBlock: {place}");
    }

    internal (int X, int Y, int Z) Place { get; }

    internal double ChangedAt { get; private set; }

    /// <summary>Known pieces that do not stand there yet, by the last look.</summary>
    internal int Missing { get; private set; }

    /// <summary>So many pieces the model stood for when it was made.</summary>
    internal int Shown { get; private set; }

    internal bool IsShown => _model != null;

    /// <summary>Mesh, objects, or on the way?</summary>
    internal BlockState State { get; private set; } = BlockState.Coming;

    /// <summary>Was it only a mesh before? Then what lies on it waits until all of it stands there.</summary>
    internal bool WasHeld { get; private set; }

    /// <summary>Was a piece added, taken away, damaged or repaired since the mesh was made?</summary>
    internal bool IsChanged => _stamp != _stampShown;

    /// <summary>The records that wait for their objects.</summary>
    internal IEnumerable<ZDO> Records => _records;

    /// <summary>So many of its pieces will be seen when the loading screen goes away.</summary>
    internal int Seen { get; private set; }

    internal long Bytes => (_model?.Bytes ?? 0L) + (_next?.Bytes ?? 0L);

    internal void Add(ZDO record, double now)
    {
        if (_records.Add(record))
        {
            Missing++;
            ChangedAt = now;
        }

        if (RuleLog.Due("RecordBlock.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordBlock.Add", RuleLog.DetailSeconds, $"RecordBlock.Add: {Place}, {Missing} missing");
        }
    }

    /// <summary>Something that lies on it: it becomes an object after the pieces, or it would fall.</summary>
    internal void AddLater(ZDO record)
    {
        _later.Add(record);
        if (RuleLog.Due("RecordBlock.AddLater", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordBlock.AddLater", RuleLog.DetailSeconds, $"RecordBlock.AddLater: {_later.Count}");
        }
    }

    /// <summary>What waited for its pieces; nothing waits any more then.</summary>
    internal List<ZDO> TakeLater()
    {
        var later = new List<ZDO>(_later);
        _later.Clear();
        ModLog.Verbose($"RecordBlock.TakeLater: {Place}, returns {later.Count}");
        return later;
    }

    /// <summary>Can only the real piece show how it looks?</summary>
    internal bool IsSingle(ZDO record)
    {
        return RuleLog.Decision("RecordBlock.IsSingle", _singles.Contains(record));
    }

    /// <summary>
    ///     The pieces whose look the record does not tell; they become objects although the rest is a mesh.
    /// </summary>
    internal List<ZDO> FindSingles()
    {
        var found = _records.Where(record => !_singles.Contains(record) && !RecordParts.IsTold(record)).ToList();
        _singles.UnionWith(found);
        ModLog.Verbose($"RecordBlock.FindSingles: {Place}, returns {found.Count} of {_records.Count}");
        return found;
    }

    /// <summary>Is the mesh too coarse for this distance?</summary>
    internal bool IsCoarse(float metres)
    {
        return RuleLog.Decision("RecordBlock.IsCoarse", IsShown && CellRules.NeedsFiner(_detail, metres));
    }

    internal void Become(BlockState state)
    {
        WasHeld = WasHeld || state == BlockState.Held;
        State = state;
        ModLog.Verbose($"RecordBlock.Become: {Place}, {state}, {Missing} missing");
    }

    /// <summary>One more of its pieces will be seen.</summary>
    internal void See()
    {
        Seen++;
        if (RuleLog.Due("RecordBlock.See", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordBlock.See", RuleLog.DetailSeconds, $"RecordBlock.See: {Place}, {Seen} seen");
        }
    }

    /// <summary>Counts again. Expected outcome: true while a piece is still missing.</summary>
    internal bool Look()
    {
        // he went on: the game does not make objects there any more, and takes away those it made
        _records.RemoveWhere(record => !record.IsValid() || record.Created || !SceneZones.Reaches(record));
        Missing = _records.Count;
        long stamp = _records.Where(record => !_singles.Contains(record))
            .Aggregate(0L, (sum, record) => sum + 1L + record.DataRevision);
        ChangedAt = stamp == _stamp ? ChangedAt : Time.time;
        _stamp = stamp;
        return RuleLog.Decision("RecordBlock.Look", Missing > 0);
    }

    /// <summary>Begins to make a model; the caller goes on with it and then calls <see cref="Built" />.</summary>
    internal IEnumerator<int> Build(BlockDetail detail, float tangent)
    {
        Look();
        Shown = Missing;
        _stampShown = _stamp;
        _detail = detail;
        _next = new BlockModel(Place, detail);
        ModLog.Verbose($"RecordBlock.Build: {Place}, {detail}, returns the steps for {Missing} record(s)");
        return _next.Build(_records.ToList(), tangent);
    }

    /// <summary>The model is ready and is shown from now on.</summary>
    internal void Built()
    {
        _model?.Destroy();
        bool broken = _next.IsBroken;
        if (broken)
        {
            _next.Destroy();
        }

        (_model, _next) = (broken ? null : _next, null);
        _model?.Show(true);
        ModLog.Verbose($"RecordBlock.Built: {Place}, broken={broken}, {Shown} piece(s)");
    }

    internal void Destroy()
    {
        _model?.Destroy();
        _next?.Destroy();
        (_model, _next) = (null, null);
        if (RuleLog.Due("RecordBlock.Destroy", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordBlock.Destroy", RuleLog.DetailSeconds, $"RecordBlock.Destroy: {Place}");
        }
    }
}
