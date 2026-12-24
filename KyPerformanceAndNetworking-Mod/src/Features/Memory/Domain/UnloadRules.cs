// UnloadRules.cs - When does the hourly cleanup of unused things run? (SAV-11)

using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Memory.Domain;

/// <summary>
///     When does the hourly cleanup of unused things run (SAV-11)? It freezes the game for a moment. A player does not
///     notice that behind a loading screen or in the menu, a server while nobody is connected. "Quiet" moments in play
///     are not guessed.
/// </summary>
internal static class UnloadRules
{
    /// <summary>Nobody has been on the server for so long.</summary>
    internal const double EmptySeconds = 60d;

    /// <summary>The menu is open for so long: the player is not just passing through.</summary>
    internal const double MenuSeconds = 3d;

    /// <summary>Later than that it runs in any case, as in the game.</summary>
    internal const double LongestSeconds = 3d * 3600d;

    /// <summary>With less free memory it does not wait.</summary>
    internal const long LowMegabytes = 700;

    /// <param name="waited">Seconds since the cleanup was due.</param>
    /// <param name="hidden">Is a loading screen up?</param>
    /// <param name="menuFor">Seconds the menu is open.</param>
    /// <param name="emptyFor">Seconds without anybody on a dedicated server; zero anywhere else.</param>
    /// <param name="freeMegabytes">Free memory of the PC; negative when nobody knows.</param>
    internal static bool Runs(double waited, bool hidden, double menuFor, double emptyFor, long freeMegabytes)
    {
        bool unnoticed = hidden || menuFor > MenuSeconds || emptyFor > EmptySeconds;
        bool pressing = waited > LongestSeconds || (freeMegabytes >= 0 && freeMegabytes < LowMegabytes);
        if (RuleLog.Due("UnloadRules.Runs", RuleLog.DetailSeconds))
        {
            RuleLog.Every("UnloadRules.Runs", RuleLog.DetailSeconds, $"UnloadRules.Runs: waited {waited:0}s, " +
                $"unnoticed={unnoticed}, pressing={pressing}, {freeMegabytes} MB free");
        }

        return unnoticed || pressing;
    }
}
