// CreationPace.cs - How many objects may be created in one go, from what they really cost (STR-02).

using System;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     How many objects may be created in one go, from what they really cost (STR-02). The game creates 10, or 100
///     behind a loading screen, on every PC. This is never slower than that.
/// </summary>
internal sealed class CreationPace
{
    internal const int MostInPlay = 60;
    internal const int MostLoading = 3000;

    /// <summary>The most milliseconds a run may ask the frame for.</summary>
    internal const double PlayBudgetMs = 4d;

    /// <summary>
    ///     Behind a loading screen: every frame costs about 25 ms beside this, so fewer and longer ones are faster.
    /// </summary>
    internal const double LoadingBudgetMs = 120d;

    /// <summary>
    ///     With so many waiting objects a run gets its full time, so a city is there as soon as in the game.
    /// </summary>
    internal const int City = 10000;

    /// <summary>
    ///     The nearest ones come as fast as possible; when so many stand there, the rest comes beside the game (user,
    ///     2026-12-27).
    /// </summary>
    internal const int Nearest = 20000;

    /// <summary>The most milliseconds of a run while a city is waiting.</summary>
    internal const double CityBudgetMs = 12d;

    // too few objects say little about the cost of one
    private const int FewestToLearn = 5;
    private const double Weight = 0.2d;
    private const double Unknown = 0d;

    /// <summary>The average milliseconds one object costs; 0 until something was measured.</summary>
    internal double CostMs { get; private set; } = Unknown;

    /// <summary>Expected outcome: at least the game's own number.</summary>
    internal int Allowed(int gameNumber, double budgetMs, bool loading)
    {
        int most = Math.Max(gameNumber, loading ? MostLoading : MostInPlay);
        int allowed = CostMs > Unknown
            ? (int)Math.Max(gameNumber, Math.Min(most, budgetMs / CostMs))
            : gameNumber;
        if (RuleLog.Due("CreationPace.Allowed", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CreationPace.Allowed", RuleLog.StatusSeconds,
                $"CreationPace.Allowed: game={gameNumber}, budget={budgetMs:0.0}ms, cost={CostMs:0.000}ms -> " +
                $"{allowed}");
        }

        return allowed;
    }

    /// <summary>
    ///     How long a run may take while the player can move. Expected outcome: the usual time, and more the more
    ///     objects are waiting.
    /// </summary>
    /// <param name="waiting">So many are still to be created.</param>
    /// <param name="standing">So many are there.</param>
    /// <param name="nearest">So many of them come as fast as possible.</param>
    /// <param name="urgent">
    ///     Is something missing right beside the player? A short frame less is better than a fall.
    /// </param>
    internal static double TimeFor(int waiting, int standing, int nearest, bool urgent)
    {
        double city = standing >= nearest ? 0d : Math.Min(1d, waiting / (double)City);
        double share = urgent ? 1d : city;
        return RuleLog.Decision("CreationPace.TimeFor", PlayBudgetMs + (CityBudgetMs - PlayBudgetMs) * share);
    }

    /// <summary>
    ///     May this run create one more? The game creates one in a hundred of all that wait in one frame: a thousand
    ///     objects of a large city at once. Expected outcome: never less than the game's smallest number.
    /// </summary>
    /// <param name="created">So many were created in this run.</param>
    /// <param name="smallest">The game's own number for a run with few objects.</param>
    /// <param name="spentMs">The time of this run so far.</param>
    /// <param name="budgetMs">The time it has.</param>
    internal static bool MayGoOn(int created, int smallest, double spentMs, double budgetMs)
    {
        return RuleLog.Decision("CreationPace.MayGoOn", created < smallest || spentMs < budgetMs);
    }

    /// <summary>Learns from what was just created. Expected outcome: the new average cost in milliseconds.</summary>
    internal double Learn(int created, double spentMs)
    {
        if (created >= FewestToLearn && spentMs > 0d)
        {
            double cost = spentMs / created;
            CostMs = CostMs > Unknown ? CostMs + (cost - CostMs) * Weight : cost;
        }

        if (RuleLog.Due("CreationPace.Learn", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CreationPace.Learn", RuleLog.StatusSeconds,
                $"CreationPace.Learn: created={created}, spent={spentMs:0.0}ms, cost={CostMs:0.000}ms");
        }

        return CostMs;
    }

    internal void Clear()
    {
        RuleLog.Verbose($"CreationPace.Clear: cost was {CostMs:0.000}ms");
        CostMs = Unknown;
    }
}
