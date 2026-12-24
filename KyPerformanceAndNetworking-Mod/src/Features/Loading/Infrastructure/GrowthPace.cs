// GrowthPace.cs - A ripe field grows up over many frames instead of a few (SIM-16).

using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     A ripe field grows up over many frames instead of a few (SIM-16). When you come back to a farm, all plants whose
///     time is over are replaced by their grown form, with an effect each, ten and more in one frame.
/// </summary>
internal static class GrowthPace
{
    private const float SoonLeast = 0.1f;
    private const float SoonMost = 1.5f;
    private const double PlantMs = 0.6d;

    // also on a PC that never has time left, a field of a hundred plants is up within 20 s
    private const float LongestPause = 0.2f;
    private static float _lastGrown;

    /// <summary>
    ///     Expected outcome: false when this frame has no time left; the plant asks again within seconds.
    /// </summary>
    internal static bool MayGrow(ref float nextLook)
    {
        bool may = SpareTime.Loading || Mathf.Abs(Time.time - _lastGrown) > LongestPause ||
                   SpareTime.Grant(WorkPriority.Low, PlantMs, false) >= PlantMs;
        if (may)
        {
            _lastGrown = Time.time;
            SpareTime.Spend(PlantMs);
        }
        else
        {
            nextLook = Time.time + Random.Range(SoonLeast, SoonMost);
        }

        LoadingFeature.Growing.Counter.Count(!may);
        ModLog.Verbose($"GrowthPace.MayGrow: returns {may}");
        return may;
    }
}
