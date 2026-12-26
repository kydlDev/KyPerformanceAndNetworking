// MapFogPatch.cs - Of the fog on the map only the uncovered part goes to the graphics card (REN-30).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Panels.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     Of the fog on the map only the uncovered part goes to the graphics card (REN-30). Written for Valheim 1.0.32; a
///     transpiler, because only the last call of the method changes.
/// </summary>
[HarmonyPatch(typeof(Minimap), "Explore", typeof(Vector3), typeof(float))]
internal static class MapFogPatch
{
    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        MethodInfo game = AccessTools.Method(typeof(Texture2D), nameof(Texture2D.Apply), Type.EmptyTypes);
        var places = code.Where(line => line.Calls(game)).ToList();
        if (places.Count != 1)
        {
            throw new InvalidOperationException($"expected the fog at one place, found {places.Count}");
        }

        places[0].opcode = OpCodes.Call;
        places[0].operand = AccessTools.Method(typeof(MapFog), nameof(MapFog.Send));
        ModLog.Verbose($"MapFogPatch: one place replaced, returns {code.Count} line(s)");
        return code;
    }
}
