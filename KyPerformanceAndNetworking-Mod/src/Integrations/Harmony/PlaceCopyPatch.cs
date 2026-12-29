// PlaceCopyPatch.cs - A village or ruin is copied from a lighter model (STR-24).

using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     A village or ruin is copied from a lighter model (STR-24). A transpiler, because the copy is one call in the
///     middle of a long method.
/// </summary>
[HarmonyPatch(typeof(ZoneSystem), "SpawnLocation")]
internal static class PlaceCopyPatch
{
    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> code = LightPlaces.Replace(instructions, nameof(LightPlaces.Place), 0);
        ModLog.Verbose($"PlaceCopyPatch: returns {code.Count} instruction(s)");
        return code;
    }
}
