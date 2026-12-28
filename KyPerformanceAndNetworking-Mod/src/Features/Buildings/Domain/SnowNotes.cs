// SnowNotes.cs - Snow that settles on a piece is told in steps instead of every second (BIO-01).

using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Buildings.Domain;

/// <summary>
///     Snow that settles on a piece is told in steps instead of every second (BIO-01). The exact amount stays on the PC
///     that takes care of the piece. When somebody else changes the amount, with a shovel for example, that counts.
/// </summary>
/// <typeparam name="TKey">The name of a piece.</typeparam>
internal sealed class SnowNotes<TKey>
{
    /// <summary>Nobody sees a smaller change.</summary>
    internal const float Step = 0.02f;

    internal const float Full = 1f;
    private const int Most = 50000;
    private readonly Dictionary<TKey, (float Stored, float Exact)> _notes = new();

    internal int Count => _notes.Count;

    /// <summary>
    ///     The exact amount. Expected outcome: what is stored when nothing is noted or somebody changed it.
    /// </summary>
    internal float Read(TKey piece, float stored)
    {
        bool noted = _notes.TryGetValue(piece, out (float Stored, float Exact) note);
        float amount = noted && Exactly.Same(note.Stored, stored) ? note.Exact : stored;
        if (RuleLog.Due("SnowNotes.Read", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SnowNotes.Read", RuleLog.DetailSeconds, $"SnowNotes.Read: stored {stored:0.000}, returns " +
                                                                   $"{amount:0.000}");
        }

        return amount;
    }

    /// <summary>More snow lies on it. Expected outcome: true when that is to be stored and told now.</summary>
    internal bool MustStore(TKey piece, float stored, float amount)
    {
        bool must = amount >= Full || amount < stored || amount - stored >= Step || _notes.Count >= Most;
        if (must)
        {
            _notes.Remove(piece);
        }
        else
        {
            _notes[piece] = (stored, amount);
        }

        if (RuleLog.Due("SnowNotes.MustStore", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SnowNotes.MustStore", RuleLog.DetailSeconds, $"SnowNotes.MustStore: {amount:0.000} for " +
                                                                        $"{stored:0.000}, returns {must}");
        }

        return must;
    }

    internal void Clear()
    {
        RuleLog.Verbose($"SnowNotes.Clear: {_notes.Count} note(s)");
        _notes.Clear();
    }
}
