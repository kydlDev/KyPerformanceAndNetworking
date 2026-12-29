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
    private const int FirstShift = 30;
    private const int SecondShift = 27;
    private const int LastShift = 31;
    private const int UnusedBits = 11;
    private const double Range = 1UL << (64 - UnusedBits);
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
            ulong mixed = (_state ^ (_state >> FirstShift)) * FirstPrime;
            mixed = (mixed ^ (mixed >> SecondShift)) * SecondPrime;
            mixed ^= mixed >> LastShift;
            return RuleLog.Decision("Dice.Throw", (mixed >> UnusedBits) / Range);
        }
    }
}
