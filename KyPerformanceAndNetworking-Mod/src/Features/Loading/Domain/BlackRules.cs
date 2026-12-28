// BlackRules.cs - What may be left out while the picture is black (STR-23).

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     What may be left out while the picture is black (STR-23). The game draws the whole base behind the black, and it
///     moves the player two seconds after the start although the picture is black after one.
/// </summary>
internal static class BlackRules
{
    internal const float JustAfter = 0.01f;

    /// <summary>The game moves the player when its clock shows this.</summary>
    internal const float GameMoves = 2f;

    // the pictures and shapes of what is new still go to the graphics card bit by bit: without any frame the first one
    // the player sees would take all of it
    private const int EveryFrame = 8;

    /// <summary>Is this one of the frames that are drawn?</summary>
    internal static bool MustDraw(bool black, int frame)
    {
        return RuleLog.Decision("BlackRules.MustDraw", !black || frame % EveryFrame == 0);
    }

    /// <summary>Expected outcome: the game's clock, set forward to the move once nobody sees anything.</summary>
    internal static float Clock(float clock, bool black)
    {
        return RuleLog.Decision("BlackRules.Clock", black && clock < GameMoves ? GameMoves + JustAfter : clock);
    }
}
