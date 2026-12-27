// RecordBlock.cs - One far block of buildings that is drawn before its pieces exist (REN-36).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>One far block of buildings that is drawn before its pieces exist (REN-36).</summary>
internal sealed class RecordBlock
{
    private readonly HashSet<ZDO> _records = new(new SameRecord());
    private BlockModel _model;
    private BlockModel _next;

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
        _records.RemoveWhere(record => !record.IsValid() || record.Created || !SceneBook.Reaches(record));
        Missing = _records.Count;
        return RuleLog.Decision("RecordBlock.Look", Missing > 0);
    }

    /// <summary>Begins to make a model; the caller goes on with it and then calls <see cref="Built" />.</summary>
    internal IEnumerator<int> Build(BlockDetail detail, float tangent)
    {
        Look();
        Shown = Missing;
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
