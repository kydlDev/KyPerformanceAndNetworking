// BuildingCell.cs - One block of buildings: its pieces, or one model for all of them (REN-02).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     One block of buildings: its pieces, or one model for all of them (REN-02). While a better model is made for a
///     player who comes nearer, the one before stays.
/// </summary>
internal sealed class BuildingCell
{
    private readonly HashSet<WearNTear> _pieces = new();
    private BlockModel _model;
    private BlockModel _next;

    internal BuildingCell((int X, int Y, int Z) place)
    {
        Place = place;
        ModLog.Verbose($"BuildingCell: {place}");
    }

    internal (int X, int Y, int Z) Place { get; }

    internal int Count => _pieces.Count;

    internal double ChangedAt { get; private set; }

    /// <summary>Single pieces until then, because the player works on one of them.</summary>
    internal double TouchedUntil { get; private set; }

    /// <summary>Is there one model for the block?</summary>
    internal bool IsBuilt => _model != null;

    /// <summary>Which models of its pieces it is made of.</summary>
    internal BlockDetail Detail => _model?.Detail ?? BlockDetail.Coarse;

    /// <summary>Is the one model shown?</summary>
    internal bool IsOne => _model is { IsShown: true };

    /// <summary>Joining it went wrong once: it stays with the game.</summary>
    internal bool IsBroken { get; private set; }

    internal long Bytes => (_model?.Bytes ?? 0L) + (_next?.Bytes ?? 0L);

    /// <summary>Why are pieces of this block drawn one by one?</summary>
    internal string Why()
    {
        string why = "in a shown block";
        if (IsBroken)
        {
            why = "block is broken";
        }
        else if (_pieces.Count < CellRules.LeastPieces)
        {
            why = "too few in the block";
        }
        else if (!IsBuilt)
        {
            why = "block has no model";
        }
        else if (!IsOne)
        {
            why = "model is not shown";
        }
        else
        {
            // the piece itself cannot be joined
        }

        return RuleLog.Decision("BuildingCell.Why", why);
    }

    /// <summary>Is the piece one of those that are joined?</summary>
    internal bool Has(WearNTear piece)
    {
        return RuleLog.Decision("BuildingCell.Has", _pieces.Contains(piece));
    }

    internal void Add(WearNTear piece, double now)
    {
        _pieces.Add(piece);
        Dissolve(now);
        if (RuleLog.Due("BuildingCell.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BuildingCell.Add", RuleLog.DetailSeconds, $"BuildingCell.Add: {Place}, {_pieces.Count} " +
                                                                     $"piece(s)");
        }
    }

    internal void Remove(WearNTear piece, double now)
    {
        if (_pieces.Remove(piece))
        {
            Dissolve(now);
        }

        if (RuleLog.Due("BuildingCell.Remove", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BuildingCell.Remove", RuleLog.DetailSeconds, $"BuildingCell.Remove: {Place}, " +
                                                                        $"{_pieces.Count} piece(s)");
        }
    }

    /// <summary>Back to single pieces; the one model is thrown away.</summary>
    internal void Dissolve(double now)
    {
        _model?.Destroy();
        _next?.Destroy();
        (_model, _next, ChangedAt) = (null, null, now);
        if (RuleLog.Due("BuildingCell.Dissolve", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BuildingCell.Dissolve", RuleLog.DetailSeconds, $"BuildingCell.Dissolve: {Place}");
        }
    }

    /// <summary>The player points at a piece: single pieces for a moment, so its colour is seen.</summary>
    internal void Touch(double until)
    {
        TouchedUntil = until;
        Show(false);
        if (RuleLog.Due("BuildingCell.Touch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BuildingCell.Touch", RuleLog.DetailSeconds, $"BuildingCell.Touch: {Place}, until " +
                                                                       $"{until:0.0}");
        }
    }

    /// <summary>Is every piece still what was joined?</summary>
    internal bool IsSame()
    {
        return RuleLog.Decision("BuildingCell.IsSame", _model == null || _model.IsSame());
    }

    /// <summary>Compares the next pieces of the shown model.</summary>
    internal Likeness Compare(int parts)
    {
        return RuleLog.Decision("BuildingCell.Compare", _model?.Compare(parts) ?? Likeness.Same);
    }

    internal void Show(bool one)
    {
        _model?.Show(one);
        if (RuleLog.Due("BuildingCell.Show", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BuildingCell.Show", RuleLog.DetailSeconds, $"BuildingCell.Show: {Place}, one={one}");
        }
    }

    /// <summary>
    ///     Begins to make a model; the caller goes on with it step by step and then calls <see cref="Built" />.
    /// </summary>
    internal IEnumerator<int> Build(BlockDetail detail, float tangent)
    {
        _next = new BlockModel(Place, detail);
        ModLog.Verbose($"BuildingCell.Build: {Place}, returns the steps for {_pieces.Count} piece(s), {detail}");
        return _next.Build(_pieces.ToList(), tangent, _model);
    }

    /// <summary>The new model is ready and takes the place of the one before in the same moment.</summary>
    internal void Built(double now)
    {
        bool shown = IsOne;
        IsBroken = _next.IsBroken;
        if (IsBroken)
        {
            Dissolve(now);
        }
        else
        {
            _model?.Destroy();
            (_model, _next) = (_next, null);
            Show(shown);
        }

        ModLog.Verbose($"BuildingCell.Built: {Place}, broken={IsBroken}, shown={shown}");
    }
}
