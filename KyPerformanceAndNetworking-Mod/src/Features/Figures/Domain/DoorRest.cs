// DoorRest.cs - Does a door stand still, so that its animation can be off? (SIM-30)

namespace KyPerformanceAndNetworking.Features.Figures.Domain;

/// <summary>
///     Does a door stand still, so that its animation can be off (SIM-30)? Only when it is all the way open or shut, as
///     its data says, and its movement is over.
/// </summary>
internal static class DoorRest
{
    // the movement is over at 1; a little more, so the last picture of it was surely shown
    private const float Over = 1.1f;

    // a pose without a movement
    private const float NoLength = 0.02f;

    /// <param name="changes">Does it go from one state to the other now?</param>
    /// <param name="fits">Is it open when its data says open, and shut when it says shut?</param>
    /// <param name="loops">Does the animation of this state start again and again?</param>
    /// <param name="length">Seconds of the animation of this state.</param>
    /// <param name="progress">How often it was played, 1 is once to its end.</param>
    internal static bool StandsStill(bool changes, bool fits, bool loops, float length, float progress)
    {
        bool over = length <= NoLength || (!loops && progress >= Over);
        return RuleLog.Decision("DoorRest.StandsStill", !changes && fits && over);
    }
}
