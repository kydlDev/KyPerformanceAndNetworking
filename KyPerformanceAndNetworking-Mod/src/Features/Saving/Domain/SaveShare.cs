// SaveShare.cs - Is a copy of only the written objects shorter than the game's copy of everything? (SAV-01)

namespace KyPerformanceAndNetworking.Features.Saving.Domain;

/// <summary>
///     Is a copy of only the written objects shorter than the game's copy of everything (SAV-01)? One by one is slower
///     for each object, so it only pays while a part of the world is written.
/// </summary>
internal static class SaveShare
{
    private const double Most = 0.7d;

    /// <param name="written">Objects this save writes.</param>
    /// <param name="all">Objects of the world.</param>
    internal static bool IsWorthIt(int written, int all)
    {
        return RuleLog.Decision("SaveShare.IsWorthIt", written < all * Most);
    }
}
