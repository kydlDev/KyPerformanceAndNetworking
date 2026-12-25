// GroundReach.cs - How far the ground may be raised or lowered from where the world was made (OPT-09).

namespace KyPerformanceAndNetworking.Features.Gameplay.Domain;

/// <summary>
///     How far the ground may be raised or lowered from where the world was made (OPT-09). The game allows 8 m and cuts
///     everything beyond it off each time it loads the ground.
/// </summary>
internal static class GroundReach
{
    /// <summary>Metres the game allows, up and down.</summary>
    internal const float Usual = 8f;

    private const float Exactness = 0.01f;

    /// <summary>
    ///     The game's own limit of a number, wider when it is the 8 m of the ground. Expected outcome: any other limit
    ///     stays as it is, also one that another mod has widened already.
    /// </summary>
    /// <param name="value">The height or the change of the height.</param>
    /// <param name="least">The game's lower end.</param>
    /// <param name="most">The game's upper end.</param>
    /// <param name="metres">Metres allowed up and down.</param>
    internal static float Limit(float value, float least, float most, float metres)
    {
        float middle = (least + most) * 0.5f;
        bool wider = IsOfTheGround(least, most) && metres > Usual;
        (float low, float high) = wider ? (middle - metres, middle + metres) : (least, most);
        float atLeast = value < low ? low : value;
        return RuleLog.Decision("GroundReach.Limit", atLeast > high ? high : atLeast);
    }

    /// <summary>Metres that count now: the wanted ones while the change may act, else the game's own.</summary>
    internal static float Metres(bool allowed, int wanted)
    {
        return RuleLog.Decision("GroundReach.Metres", allowed && wanted > Usual ? wanted : Usual);
    }

    private static bool IsOfTheGround(float least, float most)
    {
        float difference = most - least - 2f * Usual;
        return RuleLog.Decision("GroundReach.IsOfTheGround", difference < Exactness && difference > -Exactness);
    }
}
