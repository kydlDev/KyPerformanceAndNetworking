// BuildingsFallPatch.cs - Only for lab tests: buildings of a test world may fall as in the game.

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Bootstrap;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     Only for lab tests, attached by nobody else: KyModBenchmark keeps every building of a test world standing, and
///     here its answer is left out, so that the answer of the game counts.
/// </summary>
internal static class BuildingsFallPatch
{
    private const string Keeper = "KyModBenchmark.Play.TestObjects";
    private static HarmonyLib.Harmony _harmony;

    /// <summary>Does what nothing holds fall down?</summary>
    internal static bool MayFall { get; set; }

    /// <summary>Expected outcome: true when somebody keeps buildings standing here, and is asked first now.</summary>
    internal static bool Attach()
    {
        Type keeper = AccessTools.TypeByName(Keeper);
        if (keeper != null && _harmony == null)
        {
            _harmony = new HarmonyLib.Harmony($"{Plugin.ModGuid}.test.fall");
            _harmony.Patch(AccessTools.Method(keeper, "Stands"),
                new HarmonyMethod(typeof(BuildingsFallPatch), nameof(Prefix)));
        }

        ModLog.Info($"BuildingsFallPatch.Attach: somebody keeps them={keeper != null}");
        return keeper != null;
    }

    // false: the answer of the game counts
    private static bool Prefix()
    {
        return RuleLog.Decision("BuildingsFallPatch.Prefix", !MayFall);
    }
}
