// ShelterPicture.cs - Must the picture from above be made again? (REN-38)

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     Must the picture from above be made again (REN-38)? It tells rain and snow what is under a roof. The game makes
///     it once a second, with the finest models of everything around you, also when nothing has changed.
/// </summary>
internal static class ShelterPicture
{
    /// <summary>It is large enough to walk so far, in metres.</summary>
    internal const float Walked = 6f;

    /// <summary>Another floor is another picture, in metres.</summary>
    internal const float Climbed = 3f;

    /// <summary>The longest time, for what nobody tells about, such as a felled tree, in seconds.</summary>
    internal const double Longest = 10d;

    /// <param name="walked">Metres since the last picture, along the ground.</param>
    /// <param name="climbed">Metres since then, up or down.</param>
    /// <param name="pieces">Did a building part come or go since then?</param>
    /// <param name="age">Seconds since then.</param>
    internal static bool IsNeeded(float walked, float climbed, bool pieces, double age)
    {
        bool moved = walked >= Walked || climbed >= Climbed;
        bool old = age >= Longest || age < 0d;
        return RuleLog.Decision("ShelterPicture.IsNeeded", pieces || moved || old);
    }
}
