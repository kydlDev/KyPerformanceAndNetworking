// FreshContent.cs - A chest reads its content in the moment it is used (FIX-33).

using System;
using HarmonyLib;

namespace KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

/// <summary>
///     A chest reads its content in the moment it is used (FIX-33). The game looks once a second, and not at all while
///     the chest is open: whoever opens it right after somebody else sees the old content, and his first move stores
///     that and overwrites what the other one did.
/// </summary>
internal static class FreshContent
{
    private static readonly Func<Container, bool> Load =
        AccessTools.MethodDelegate<Func<Container, bool>>(AccessTools.Method(typeof(Container), "Load"));

    /// <summary>Expected outcome: true when there was something new to read.</summary>
    internal static bool Renew(Container chest)
    {
        return RuleLog.Decision("FreshContent.Renew", Load(chest));
    }

    /// <summary>Nothing happens when the last content that was read is still the newest.</summary>
    internal static void Read(Container chest)
    {
        bool news = Load(chest);
        WorldFixes.Contents.Counter.Count(news);
        if (RuleLog.Due("FreshContent.Read", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FreshContent.Read", RuleLog.DetailSeconds, $"FreshContent.Read: {chest.name}, news={news}");
        }
    }
}
