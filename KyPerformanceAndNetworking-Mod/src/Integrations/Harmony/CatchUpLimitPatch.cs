// CatchUpLimitPatch.cs - Once a frame: may physics still catch up as far as the game wants? (SIM-25)

using HarmonyLib;
using KyPerformanceAndNetworking.Features.SlowFrames.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Once a frame: may physics still catch up as far as the game wants (SIM-25)?</summary>
[HarmonyPatch(typeof(Game), "Update")]
internal static class CatchUpLimitPatch
{
    internal static void Postfix() => CatchUpLimit.Frame();
}
