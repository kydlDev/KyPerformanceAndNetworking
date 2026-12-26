// SlowCauses.cs - Writes into the log what makes a slow frame (OWN-10). Off by default.

using System;
using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.SlowFrames.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.SlowFrames.Infrastructure;

/// <summary>
///     Writes into the log what makes a slow frame (OWN-10): a mod, a cleanup of the memory, or saving the world. For
///     the admin of a server who wants to know what to look at. Names of mods only, nothing about players.
/// </summary>
internal static class SlowCauses
{
    private const double MsPerSecond = 1000d;
    private static readonly FrameCauses Causes = new();
    private static readonly List<string> Game = new();
    private static int _collections;
    private static bool _saved;

    /// <summary>A part of a mod ran, on the main thread.</summary>
    internal static void Ran(string part, double ms)
    {
        Causes.Ran(part, ms);
        if (RuleLog.Due("SlowCauses.Ran", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SlowCauses.Ran", RuleLog.DetailSeconds, $"SlowCauses.Ran: {part}, {ms:0.00}ms");
        }
    }

    // the length of a frame is known when the next one begins
    internal static void Round(float now)
    {
        int collections = GC.CollectionCount(0);
        bool saves = ZNet.instance.IsSaving();
        Game.Clear();
        if (collections != _collections)
        {
            Game.Add("cleanup of unused memory");
        }

        if (saves || _saved)
        {
            Game.Add("saving the world");
        }

        _collections = collections;
        _saved = saves;
        string slow = Causes.FrameEnds(now, Time.unscaledDeltaTime * MsPerSecond, Game);
        Tell(slow);
        Tell(Causes.Summary(now));
        SlowCausesFeature.Causes.Counter.Count(slow != null);
        if (RuleLog.Due("SlowCauses.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SlowCauses.Round", RuleLog.DetailSeconds, $"SlowCauses.Round: at {now:0}s, saves={saves}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"SlowCauses.Forget: {_collections} cleanup(s) so far");
        Causes.Clear();
        _saved = false;
    }

    private static void Tell(string line)
    {
        if (line != null)
        {
            ModLog.Info(line);
        }

        if (RuleLog.Due("SlowCauses.Tell", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SlowCauses.Tell", RuleLog.DetailSeconds, $"SlowCauses.Tell: line={line != null}");
        }
    }
}
