// AskForItemPatch.cs - An item that does not fit is not asked for (OWN-08b).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>An item that does not fit is not asked for (OWN-08b).</summary>
[HarmonyPatch(typeof(ItemDrop), nameof(ItemDrop.RequestOwn))]
internal static class AskForItemPatch
{
    internal static bool Prefix(ItemDrop __instance)
    {
        bool ask = BagRoom.MayAsk(__instance);
        if (RuleLog.Due("AskForItemPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("AskForItemPatch", RuleLog.DetailSeconds, $"AskForItemPatch: returns {ask}");
        }

        return ask;
    }
}
