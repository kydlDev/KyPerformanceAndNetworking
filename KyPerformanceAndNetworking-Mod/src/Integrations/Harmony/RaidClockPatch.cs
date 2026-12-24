// RaidClockPatch.cs - A raid ends on time, also when everybody ran away (FIX-24).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A raid ends on time, also when everybody ran away (FIX-24). In the game its clock stands still
/// then.</summary>
[HarmonyPatch(typeof(RandomEvent), nameof(RandomEvent.Update))]
internal static class RaidClockPatch
{
    internal static void Prefix(bool server, ref bool playerInArea)
    {
        bool goesOn = server && !playerInArea && ServerChoice.Allows;
        playerInArea |= goesOn;
        GameplayFeature.Raids.Counter.Count(goesOn);
        if (RuleLog.Due("RaidClockPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RaidClockPatch", RuleLog.DetailSeconds, $"RaidClockPatch: goes on alone={goesOn}");
        }
    }
}
