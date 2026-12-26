// RecordKindPatch.cs - A new record knows now what it is (NET-37).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A new record knows now what it is (NET-37): the game puts it into its zone before that.</summary>
[HarmonyPatch(typeof(ZDO), nameof(ZDO.SetPrefab))]
internal static class RecordKindPatch
{
    internal static void Postfix(ZDO __instance)
    {
        KindSearch.Heard(__instance);
        if (RuleLog.Due("RecordKindPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordKindPatch", RuleLog.DetailSeconds, $"RecordKindPatch: {__instance.m_uid}");
        }
    }
}
