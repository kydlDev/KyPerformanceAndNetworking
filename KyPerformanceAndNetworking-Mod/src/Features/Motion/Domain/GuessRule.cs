// GuessRule.cs - Is a place news, or would the others guess it right? (NET-35).

namespace KyPerformanceAndNetworking.Features.Motion.Domain;

/// <summary>
///     Is a place news, or would the others guess it right (NET-35)? Who goes on as told is not told again for a
///     quarter of a second. Whoever turns or stops is told at once.
/// </summary>
internal static class GuessRule
{
    internal const double MostSeconds = 0.25d;
    private const float Metres = 0.1f;

    internal static bool IsNews(Spot told, Spot speed, double seconds, Spot now)
    {
        Spot wrong = told + speed * (float)seconds - now;
        return RuleLog.Decision("GuessRule.IsNews", seconds >= MostSeconds || wrong.Length > Metres);
    }
}
