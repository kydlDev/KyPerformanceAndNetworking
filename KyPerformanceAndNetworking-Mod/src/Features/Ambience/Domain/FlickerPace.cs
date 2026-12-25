// FlickerPace.cs - How often does a lamp flicker, seen from here? (REN-09)

namespace KyPerformanceAndNetworking.Features.Ambience.Domain;

/// <summary>
///     How often does a lamp flicker, seen from here (REN-09)? Near ones in every picture, others only some times a
///     second. The flicker follows the clock, so nobody is late or early.
/// </summary>
internal static class FlickerPace
{
    private const float Near = 15f;
    private const float Middle = 30f;
    private const float MiddleSeconds = 1f / 15f;
    private const float FarSeconds = 1f / 8f;

    /// <summary>Expected outcome: the seconds until the next flicker; 0 means in every picture.</summary>
    internal static float Pause(float distance)
    {
        float result = 0f;
        if (distance >= Middle)
        {
            result = FarSeconds;
        }
        else if (distance >= Near)
        {
            result = MiddleSeconds;
        }
        else
        {
            // in every picture
        }

        return RuleLog.Decision("FlickerPace.Pause", result);
    }
}
