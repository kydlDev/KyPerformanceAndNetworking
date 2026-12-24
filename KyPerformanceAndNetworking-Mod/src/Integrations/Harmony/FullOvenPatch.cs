// FullOvenPatch.cs - What a full cooking station cannot take falls to the ground (OWN-07).

using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>What a full cooking station cannot take falls to the ground (OWN-07).</summary>
[HarmonyPatch(typeof(CookingStation), "RPC_AddItem")]
internal static class FullOvenPatch
{
    internal static void Prefix(CookingStation __instance, ZNetView ___m_nview, string itemName)
    {
        bool full = ___m_nview.IsOwner() && IsFull(__instance, ___m_nview.GetZDO());
        if (full)
        {
            LostItems.Drop(ObjectDB.instance.GetItemPrefab(itemName), __instance.transform.position);
        }

        NetworkingFeature.Stations.Counter.Count(full);
        ModLog.Verbose($"FullOvenPatch: {__instance.name}, full={full}");
    }

    private static bool IsFull(CookingStation station, ZDO record)
    {
        bool result = Enumerable.Range(0, station.m_slots.Length).All(slot => record.GetString($"slo" +
            $"t{slot}").Length > 0);
        return RuleLog.Decision("FullOvenPatch.IsFull", result);
    }
}
