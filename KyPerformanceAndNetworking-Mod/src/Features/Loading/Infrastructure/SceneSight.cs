// SceneSight.cs - Where the player looks and runs, so that what he sees comes first (STR-02).

using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>Where the player looks and runs, so that what he sees comes first (STR-02).</summary>
internal static class SceneSight
{
    internal static ViewOrder Order { get; } = new();

    /// <summary>On a dedicated server nobody looks, then all directions are equal.</summary>
    internal static void Look(Vector3 player)
    {
        Camera camera = Utils.GetMainCamera();
        Vector3 sight = camera != null ? camera.transform.forward : Vector3.zero;
        Order.Arriving = SpareTime.Loading;
        Order.Look((player.x, player.z), player.y > AwakeInsides.InsideFrom, (sight.x, sight.z),
            Time.unscaledTimeAsDouble);
        if (RuleLog.Due("SceneSight.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneSight.Look", RuleLog.DetailSeconds, $"SceneSight.Look: camera={camera != null}, " +
                                                                         $"something missing beside the " +
                                                                         $"player={SceneBook.NearMissing}");
        }
    }
}
