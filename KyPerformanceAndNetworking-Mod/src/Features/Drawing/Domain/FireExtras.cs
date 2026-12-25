// FireExtras.cs - Which of the small effects of a fire may rest, seen from here? (REN-14)

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     Which of the small effects of a fire may rest, seen from here (REN-14)? A brazier has seven: two flames, small
///     flames, sparks, puffs and two spots of glow. From afar only the largest flame and the glow are seen.
/// </summary>
internal static class FireExtras
{
    /// <summary>Nearer than this every fire is complete.</summary>
    internal const float Near = 12f;

    // one particle of about 20 points in a picture that is 1080 points high
    private const float Small = 0.02f;

    /// <summary>May it rest?</summary>
    /// <param name="gone">Does it rest already?</param>
    /// <param name="grain">The size of one particle in metres; 0 for the main flame, which stays.</param>
    /// <param name="distance">Metres from the eye.</param>
    /// <param name="tangent">The tangent of half the camera's angle.</param>
    internal static bool MayRest(bool gone, float grain, float distance, float tangent)
    {
        bool result = grain > 0f && distance > Near && PictureShare.MayGo(gone, PictureShare.Of(grain, distance,
            tangent), Small);
        return RuleLog.Decision("FireExtras.MayRest", result);
    }
}
