// FirstHit.cs - The tries of a search are calculated in batches, and the first one that fits counts (STR-20).

using System;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     The tries of a search are calculated in batches, and the first one that fits counts (STR-20), as if they had
///     been tried one after the other.
/// </summary>
internal static class FirstHit
{
    /// <param name="tries">So many tries at most.</param>
    /// <param name="batch">So many are calculated at once.</param>
    /// <param name="calculate">Throws the dice for so many tries and calculates them.</param>
    /// <param name="fits">Does this try of the batch fit?</param>
    /// <param name="giveBack">The dice go back to where they stood after so many tries of the batch.</param>
    /// <returns>The place in its batch of the try that fits, -1 when none does.</returns>
    internal static int Find(int tries, int batch, Action<int> calculate, Func<int, bool> fits, Action<int> giveBack)
    {
        int hit = -1;
        for (int from = 0; from < tries && hit < 0; from += batch)
        {
            int count = Math.Min(batch, tries - from);
            calculate(count);
            int one = 0;
            while (one < count && !fits(one))
            {
                one++;
            }

            if (one < count)
            {
                hit = one;
                giveBack(one + 1);
            }
        }

        return RuleLog.Decision("FirstHit.Find", hit);
    }
}
