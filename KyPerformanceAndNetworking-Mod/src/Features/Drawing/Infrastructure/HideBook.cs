// HideBook.cs - Who wants a part of the picture left out? (REN-05, BIO-02, BIO-03)

using System.Collections.Generic;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Who wants a part of the picture left out (REN-05, BIO-02, BIO-03, REN-31)? The engine has one switch for it, and
///     three of our features use it: too small from here, behind a wall, and below the ground. It is drawn again when
///     none of them wants it gone.
/// </summary>
internal static class HideBook
{
    internal const int TooSmall = 1;
    internal const int BehindWalls = 2;
    internal const int UnderGround = 4;

    private static readonly Dictionary<Renderer, int> Reasons = new();

    /// <summary>Did one of ours leave it out? Otherwise the switch belongs to the game or another mod.</summary>
    internal static bool IsOurs(Renderer part)
    {
        return RuleLog.Decision("HideBook.IsOurs", Reasons.ContainsKey(part));
    }

    internal static void Set(Renderer part, int reason, bool hidden)
    {
        Reasons.TryGetValue(part, out int before);
        int now = hidden ? before | reason : before & ~reason;
        if (now == 0)
        {
            Reasons.Remove(part);
        }
        else
        {
            Reasons[part] = now;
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
