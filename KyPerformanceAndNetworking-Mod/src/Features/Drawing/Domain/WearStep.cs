// WearStep.cs - Which of its three looks does a building piece show with this health? (REN-36)

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     Which of its three looks does a building piece show with this health (REN-36)? The game's own limits.
/// </summary>
internal static class WearStep
{
    internal const int New = 0;
    internal const int Worn = 1;
    internal const int Broken = 2;

    private const float WornFrom = 0.75f;
    private const float BrokenFrom = 0.25f;

    /// <param name="health">What the record says.</param>
    /// <param name="full">The health of a new one.</param>
    internal static int Of(float health, float full)
    {
        // building tools make pieces with a full health of 0: a share that is no number counts as broken in the game
        float share = health / full;
        int worn = share > BrokenFrom ? Worn : Broken;
        return RuleLog.Decision("WearStep.Of", share > WornFrom ? New : worn);
    }
}
