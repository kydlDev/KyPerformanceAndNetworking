// FullFermenterPatch.cs - What a full fermenter cannot take falls to the ground (OWN-07).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>What a full fermenter cannot take falls to the ground (OWN-07).</summary>
[HarmonyPatch(typeof(Fermenter), "RPC_AddItem")]
internal static class FullFermenterPatch
{
    internal static void Prefix(Fermenter __instance, ZNetView ___m_nview, int nameHash)
    {
        bool full = ___m_nview.IsOwner() && IsFull(__instance, ___m_nview.GetZDO());
        if (full)
        {
            LostItems.Drop(ObjectDB.instance.GetItemPrefab(nameHash), __instance.transform.position);
        }

        NetworkingFeature.Stations.Counter.Count(full);
        ModLog.Verbose($"FullFermenterPatch: {__instance.name}, full={full}");
    }

    private static bool IsFull(Fermenter station, ZDO record)
    {
        return RuleLog.Decision("FullFermenterPatch.IsFull", station.enabled && record.GetInt(ZDOVars.s_content) != 0);
    }
}
