// VegetationLoopPatch.cs - A copy of the game's plant loop that notes places and spawns nothing (REN-18, compared).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Bootstrap;
using KyPerformanceAndNetworking.Features.FarView.Infrastructure;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     ZoneSystem.PlaceVegetation is copied (the game's method itself is not changed). In the copy the calls that need
///     a finished zone or that create objects go to LoopForest. The copy is made on first use: only a test asks for it.
/// </summary>
internal static class VegetationLoopPatch
{
    // the call of the game, by its type and name, and the method of LoopForest that stands in for it
    private static readonly Dictionary<(Type, string), string> Calls = new()
    {
        [(typeof(Object), "Instantiate")] = nameof(LoopForest.Note),
        [(typeof(ZNetView), "SetLocalScale")] = nameof(LoopForest.Scale),
        [(typeof(ZoneSystem), "IsBlocked")] = nameof(LoopForest.Blocked),
        [(typeof(ZoneSystem), "GetGroundData")] = nameof(LoopForest.Ground),
        [(typeof(ZoneSystem), "GetStaticSolidHeight")] = nameof(LoopForest.NoSolid),
        [(typeof(ZoneSystem), "GetTerrainDelta")] = nameof(LoopForest.Delta),
        [(typeof(ZoneSystem), "InsideClearArea")] = nameof(LoopForest.Cleared),
        [(typeof(Heightmap), "GetVegetationMask")] = nameof(LoopForest.Mask),
        [(typeof(Heightmap), "GetOceanDepth")] = nameof(LoopForest.Depth),
        [(typeof(Heightmap), "HaveBiome")] = nameof(LoopForest.Has)
    };

    private static bool _made;

    /// <summary>The trees of one zone as the game's own loop places them.</summary>
    internal static List<(int Kind, Matrix4x4 At)> Guess(Vector2s zone)
    {
        if (!_made)
        {
            var harmony = new HarmonyLib.Harmony($"{Plugin.ModGuid}.vegetationLoop");
            harmony.CreateReversePatcher(AccessTools.Method(typeof(ZoneSystem), "PlaceVegetation"),
                new HarmonyMethod(typeof(VegetationLoopPatch), nameof(Loop))).Patch();
            _made = true;
        }

        var forest = new LoopForest(zone);
        LoopForest.Now = forest;
        try
        {
            Loop(ZoneSystem.instance, zone, forest.Middle, null, null, null, ZoneSystem.SpawnMode.Full, null);
        }
        finally
        {
            forest.Done();
            LoopForest.Now = null;
        }

        ModLog.Verbose($"VegetationLoopPatch.Guess: zone {zone.x} {zone.y}, {forest.Trees.Count} tree(s)");
        return forest.Trees;
    }

    // the body is replaced by the game's loop; the list of clear areas is a private type of the game
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Loop(ZoneSystem zones, Vector2s zone, Vector3 middle, Transform parent, Heightmap map,
        object areas, ZoneSystem.SpawnMode mode, List<GameObject> spawned)
    {
        IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code)
        {
            ModLog.Verbose($"VegetationLoopPatch.Transpiler: calls to look for: {Calls.Count}");
            return RuleLog.Decision("VegetationLoopPatch.Transpiler", Rewrite(code));
        }

        ModLog.Verbose($"VegetationLoopPatch.Loop: not copied, asked for zone {zone.x} {zone.y}");
        _ = (Func<IEnumerable<CodeInstruction>, IEnumerable<CodeInstruction>>)Transpiler;
        throw new NotImplementedException($"{zones}{zone}{middle}{parent}{map}{areas}{mode}{spawned}");
    }

    private static IEnumerable<CodeInstruction> Rewrite(IEnumerable<CodeInstruction> code)
    {
        var found = new HashSet<string>();
        var result = code.ToList();
        foreach (CodeInstruction one in result)
        {
            if ((one.opcode == OpCodes.Call || one.opcode == OpCodes.Callvirt) && one.operand is MethodInfo method &&
                Calls.TryGetValue((method.DeclaringType, method.Name), out string ours))
            {
                one.opcode = OpCodes.Call;
                one.operand = AccessTools.Method(typeof(LoopForest), ours);
                found.Add(ours);
            }
        }

        ModLog.Info($"VegetationLoopPatch.Rewrite: {found.Count} of {Calls.Count} calls replaced");
        return found.Count == Calls.Count
            ? result
            : throw new InvalidOperationException(
                $"the plant loop of the game changed: only {string.Join(", ", found)} found");
    }
}
