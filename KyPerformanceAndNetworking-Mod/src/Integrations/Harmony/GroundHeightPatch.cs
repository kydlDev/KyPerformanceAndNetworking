// GroundHeightPatch.cs - The height of changed ground, each time the game loads it (OPT-09).

using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     The height of changed ground, each time the game loads it (OPT-09). Written for Valheim 1.0.32; a transpiler,
///     because the limit is a number in the middle of a long method.
/// </summary>
[HarmonyPatch(typeof(TerrainComp), "ApplyToHeightmap")]
internal static class GroundHeightPatch
{
    [HarmonyPriority(Priority.First)]
    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> code = HighGround.Widen(instructions, "TerrainComp.ApplyToHeightmap");
        ModLog.Verbose($"GroundHeightPatch: returns {code.Count} instruction(s)");
        return code;
    }
}
