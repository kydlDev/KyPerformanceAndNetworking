// SceneHurry.cs - May every frame create something, because much is missing near the player (STR-02)?

using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>May every frame create something, because much is missing near the player (STR-02)?</summary>
internal static class SceneHurry
{
    private const double MsPerSecond = 1000d;
    private static readonly CatchUpPace CatchUp = new();

    internal static bool EveryFrame => CatchUp.EveryFrame;

    /// <summary>So long a run may take while every frame creates something; 0 = the usual way.</summary>
    internal static double Ms => CatchUp.EveryFrame ? CatchUp.Ms : 0d;

    /// <summary>Walking up to a base: nearly nothing stands there yet, and much is waiting.</summary>
    internal static void Look(int standing)
    {
        bool hurry = SceneBook.NearMissing ||
                     (standing < CreationPace.Nearest && SceneBook.Waiting >= CatchUpPace.Much);
        hurry = hurry && !SpareTime.Loading && !ZNet.instance.IsDedicated();
        CatchUp.Look(Time.unscaledDeltaTime * MsPerSecond, hurry, standing + SceneBook.Waiting);

        if (RuleLog.Due("SceneHurry.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneHurry.Look", RuleLog.DetailSeconds, $"SceneHurry.Look: {standing} there, " +
                                                                    $"{SceneBook.Waiting} wait, hurry={hurry}");
        }
    }
}
