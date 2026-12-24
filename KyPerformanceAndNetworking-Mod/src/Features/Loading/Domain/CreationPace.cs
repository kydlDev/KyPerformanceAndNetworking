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
    internal const int MostLoading = 600;

    /// <summary>The most milliseconds a run may ask the frame for.</summary>
    internal const double PlayBudgetMs = 4d;

    internal const double LoadingBudgetMs = 30d;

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
