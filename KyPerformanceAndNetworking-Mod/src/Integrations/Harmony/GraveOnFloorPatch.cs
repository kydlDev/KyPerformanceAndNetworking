// GraveOnFloorPatch.cs - A tombstone on a floor below the ground stays there (FIX-01).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A tombstone on a floor below the ground stays there (FIX-01).</summary>
[HarmonyPatch(typeof(TombStone), "PositionCheck")]
internal static class GraveOnFloorPatch
{
    private const float LiftedBelow = 1f;

    // the game brings a tombstone back that is farther than this from where the player died
    private const float Rolled = 4f;

    internal static bool Prefix(TombStone __instance, ZNetView ___m_nview)
    {
        Vector3 place = __instance.transform.position;
        Vector3 died = ___m_nview.GetZDO().GetVec3(ZDOVars.s_spawnPoint, place);
        bool check = Utils.DistanceXZ(died, place) > Rolled || !FloorBelow.Holds(__instance.transform, LiftedBelow);
        ModLog.Verbose($"GraveOnFloorPatch: at {place}, returns {check}");
        return check;
    }
}
