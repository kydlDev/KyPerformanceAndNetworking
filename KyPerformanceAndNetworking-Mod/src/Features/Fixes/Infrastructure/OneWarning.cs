// OneWarning.cs - A fault that comes back all the time is written once per world.

using System.Collections.Generic;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

/// <summary>A fault that comes back all the time is written once per world.</summary>
internal static class OneWarning
{
    private static readonly HashSet<string> Said = new();

    internal static void Say(string cause, string text)
    {
        if (Said.Add(cause))
        {
            ModLog.Warn($"{cause}: {text}");
        }

        if (RuleLog.Due("OneWarning.Say", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OneWarning.Say", RuleLog.DetailSeconds, $"OneWarning.Say: {cause}, {Said.Count} cause(s)");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"OneWarning.Forget: {Said.Count} cause(s)");
        Said.Clear();
    }
}
