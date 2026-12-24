// GroundLooks.cs - Must a creature look at the ground below it again? (SIM-07)

namespace KyPerformanceAndNetworking.Features.Movement.Domain;

/// <summary>Must a creature look at the ground below it again (SIM-07)?</summary>
internal static class GroundLooks
{
    /// <summary>
    ///     In metres. The answer is only used where the ground hurts or snow slows, and there it is always new.
    /// </summary>
    internal const float Reach = 0.5f;

    /// <param name="known">Was ground found the last time?</param>
    /// <param name="matters">Does the ground hurt or slow here, or did it at the last look?</param>
    /// <param name="east">Metres since the last look.</param>
    /// <param name="north">Metres since the last look.</param>
    internal static bool MayKeep(bool known, bool matters, float east, float north)
    {
        bool keep = known && !matters && east * east + north * north < Reach * Reach;
        if (RuleLog.Due("GroundLooks.MayKeep", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundLooks.MayKeep", RuleLog.DetailSeconds, $"GroundLooks.MayKeep: known={known}, " +
                                                                        $"matters={matters}, moved " +
                                                                        $"{east:0.0}/{north:0.0}, returns {keep}");
        }

        return keep;
    }
}
