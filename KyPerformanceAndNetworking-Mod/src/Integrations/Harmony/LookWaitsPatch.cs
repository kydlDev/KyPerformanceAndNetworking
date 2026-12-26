// LookWaitsPatch.cs - A model waits for its new look: the game's list is not searched (SIM-37).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A model waits for its new look: the game's list is not searched (SIM-37).</summary>
[HarmonyPatch(typeof(MaterialMan), "QueuePropertyUpdate")]
internal static class LookWaitsPatch
{
    internal static bool Prefix(MaterialMan __instance, object __0)
    {
        bool gameToo = WaitingLooks.GameAdds(__instance, __0);
        if (RuleLog.Due("LookWaitsPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LookWaitsPatch", RuleLog.DetailSeconds, $"LookWaitsPatch: returns {gameToo}");
        }

        return gameToo;
    }
}
