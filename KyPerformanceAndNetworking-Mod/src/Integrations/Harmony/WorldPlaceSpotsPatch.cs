// WorldPlaceSpotsPatch.cs - Spots for a kind of place are judged with less work (STR-39).

using System.Collections.Generic;
using System.Diagnostics;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     Spots for a kind of place are judged with less work (STR-39). A transpiler in the steps of the search: three
///     questions in the middle of a long method. Written for Valheim 1.0.32.
/// </summary>
[HarmonyPatch(typeof(ZoneSystem), "GenerateLocationsTimeSliced", typeof(ZoneSystem.ZoneLocation), typeof(Stopwatch),
    typeof(ZPackage))]
[HarmonyPatch(MethodType.Enumerator)]
internal static class WorldPlaceSpotsPatch
{
    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> code = WorldPlaces.Replace(instructions);
        ModLog.Verbose($"WorldPlaceSpotsPatch: returns {code.Count} instruction(s)");
        return code;
    }
}
