// HideBook.cs - Who wants a part of the picture left out? (REN-05, BIO-02, BIO-03)

using System.Collections.Generic;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Who wants a part of the picture left out (REN-05, BIO-02, BIO-03, REN-31)? The engine has one switch for it, and
///     four of our features use it: too small from here, behind a wall, below the ground, and a far fire. It is drawn
///     again when none of them wants it gone.
/// </summary>
internal static class HideBook
{
    internal const int TooSmall = 1;
    internal const int BehindWalls = 2;
    internal const int UnderGround = 4;
    internal const int FarFire = 8;

    // by its number: a list of the parts themselves kept 148,000 of them in memory that were long gone
    private static readonly Dictionary<int, int> Reasons = new();

    /// <summary>Did one of ours leave it out? Otherwise the switch belongs to the game or another mod.</summary>
    internal static bool IsOurs(Renderer part)
    {
        return RuleLog.Decision("HideBook.IsOurs", Reasons.ContainsKey(part.GetInstanceID()));
    }

    /// <summary>The part is gone with its object.</summary>
    internal static void Lost(Renderer part)
    {
        // a destroyed one still knows its number; it is only null when there never was one
        bool known = !ReferenceEquals(part, null) && Reasons.Remove(part.GetInstanceID());
        if (RuleLog.Due("HideBook.Lost", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HideBook.Lost", RuleLog.DetailSeconds, $"HideBook.Lost: known={known}, {Reasons.Count} " +
                                                                  $"left out");
        }
    }

    internal static void Set(Renderer part, int reason, bool hidden)
    {
        int id = part.GetInstanceID();
        Reasons.TryGetValue(id, out int before);
        int now = hidden ? before | reason : before & ~reason;
        if (now == 0)
        {
            Reasons.Remove(id);
        }
        else
        {
            Reasons[id] = now;
        }

        if (now != before)
        {
            part.forceRenderingOff = now != 0;
        }

        if (RuleLog.Due("HideBook.Set", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HideBook.Set", RuleLog.DetailSeconds, $"HideBook.Set: {part.name}, {before} -> {now}, " +
                                                                 $"{Reasons.Count} left out");
        }
    }
}
