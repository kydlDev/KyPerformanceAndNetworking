// GroundLevelPatch.cs - How far the ground can be levelled (OPT-09).

using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     How far the ground can be levelled (OPT-09). Written for Valheim 1.0.32; a transpiler, because the limit is a
///     number in the middle of a long method.
/// </summary>
[HarmonyPatch(typeof(TerrainComp), "LevelTerrain")]
internal static class GroundLevelPatch
{
    [HarmonyPriority(Priority.First)]
    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> code = HighGround.Widen(instructions, "TerrainComp.LevelTerrain");
        ModLog.Verbose($"GroundLevelPatch: returns {code.Count} instruction(s)");
        return code;
    }
}
