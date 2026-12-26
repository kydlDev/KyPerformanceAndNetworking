// HouseHazePatch.cs - The haze of a storm stays out of houses (REN-29).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The haze of a storm stays out of houses (REN-29).</summary>
[HarmonyPatch(typeof(EnvMan), "SetEnv")]
internal static class HouseHazePatch
{
    // the game sets the haze anew in every one of its steps
    internal static void Postfix(float dt)
    {
        if (RuleLog.Due("HouseHazePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HouseHazePatch", RuleLog.DetailSeconds, $"HouseHazePatch: {dt:0.000}s");
        }

        HouseHaze.Clear(dt);
    }
}
