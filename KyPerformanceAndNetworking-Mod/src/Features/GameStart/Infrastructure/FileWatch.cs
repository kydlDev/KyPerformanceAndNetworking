// FileWatch.cs - Folders that mods watch are looked at every five seconds instead of all the time (C09).

using System.Diagnostics;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.GameStart.Domain;

namespace KyPerformanceAndNetworking.Features.GameStart.Infrastructure;

/// <summary>
///     Folders that mods watch are looked at every five seconds instead of all the time (C09). Many mods wait for a
///     change of their settings file, and the framework of the game lists each of these folders again every 0.75
///     seconds, which makes garbage. It runs on a thread of the framework.
/// </summary>
internal static class FileWatch
{
    private static readonly Stopwatch Clock = Stopwatch.StartNew();
    private static WatchTurns _turns = new();

    /// <summary>The first look at a folder is always done, later ones when it is their turn.</summary>
    internal static bool MayLook(object folder, bool dispatch)
    {
        bool may;
        lock (Clock)
        {
            may = !dispatch || _turns.IsDue(folder, Clock.Elapsed.TotalSeconds);
        }

        if (RuleLog.Take("FileWatch.MayLook", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"FileWatch.MayLook: returns {may}");
        }

        return may;
    }

    internal static void Forget()
    {
        RuleLog.Verbose($"FileWatch.Forget: after {Clock.Elapsed.TotalSeconds:0}s");
        lock (Clock)
        {
            _turns = new WatchTurns();
        }
    }
}
