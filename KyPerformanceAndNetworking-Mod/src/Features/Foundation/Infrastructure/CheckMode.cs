// CheckMode.cs - Lets the game calculate too and compares the results (FND-06). Off in normal play.

using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

/// <summary>Lets the game calculate too and compares the results (FND-06). Off in normal play.</summary>
internal static class CheckMode
{
    internal static bool On => ModSettings.CheckResults != null && ModSettings.CheckResults.Value;

    /// <summary>
    ///     Must the game's own method run after ours? Expected outcome: true in check mode, and when the feature is not
    ///     working any more.
    /// </summary>
    internal static bool GameRunsToo(FeatureUnit unit)
    {
        bool runs = On || !LifecycleRules.IsAttached(unit.State);
        if (RuleLog.Due("CheckMode.GameRunsToo", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CheckMode.GameRunsToo", RuleLog.DetailSeconds, $"CheckMode.GameRunsToo: {unit.Id} -> " +
                                                                          $"{runs}");
        }

        return runs;
    }

    /// <summary>
    ///     May a result be compared: check mode is on, the game's method ran, and the feature still works?
    /// </summary>
    internal static bool CanCompare(FeatureUnit unit, bool gameRan)
    {
        bool can = On && gameRan && LifecycleRules.IsAttached(unit.State);
        if (RuleLog.Due("CheckMode.CanCompare", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CheckMode.CanCompare", RuleLog.DetailSeconds, $"CheckMode.CanCompare: {unit.Id} -> {can}");
        }

        return can;
    }
}
