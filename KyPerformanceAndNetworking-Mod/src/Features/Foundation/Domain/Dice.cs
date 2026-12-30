// Dice.cs - Dice that throw the same row of numbers for the same start, for tests that can be repeated (T-301).

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>
///     Dice that throw the same row of numbers for the same start, for tests that can be repeated (T-301). Nothing
///     secret depends on them.
/// </summary>
internal sealed class Dice
{
    private const ulong Step = 0x9E3779B97F4A7C15UL;
    private const ulong FirstPrime = 0xBF58476D1CE4E5B9UL;
    private const ulong SecondPrime = 0x94D049BB133111EBUL;
    private const ulong FirstPart = 1UL << 30;
    private const ulong SecondPart = 1UL << 27;
    private const ulong LastPart = 1UL << 31;
    private const ulong UnusedPart = 1UL << 11;
    private const double Range = 1UL << 53;
    private ulong _state;

    internal Dice(int start)
    {
        _state = unchecked((ulong)start);
        RuleLog.Verbose($"Dice: from {start}");
    }

    /// <summary>A number from 0 to just below 1.</summary>
    internal double Throw()
    {
        unchecked
        {
            _state += Step;
            ulong mixed = (_state ^ (_state / FirstPart)) * FirstPrime;
            mixed = (mixed ^ (mixed / SecondPart)) * SecondPrime;
            mixed ^= mixed / LastPart;
            return RuleLog.Decision("Dice.Throw", mixed / UnusedPart / Range);
        }
    }
}
