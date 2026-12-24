// PingSentPatch.cs - Counts the game's signs of life that go out (NET-23).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Counts the game's signs of life that go out (NET-23): the timer is zero only right after one.</summary>
[HarmonyPatch(typeof(ZRpc), nameof(ZRpc.Update))]
internal static class PingSentPatch
{
    internal static void Postfix(ZRpc __instance, float dt, float ___m_pingTimer)
    {
        if (dt > 0f && ___m_pingTimer <= 0f)
        {
            ServerEdits.PingSent(__instance);
        }

        if (RuleLog.Due("PingSentPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PingSentPatch", RuleLog.DetailSeconds,
                $"PingSentPatch: timer={___m_pingTimer:0.00}s");
        }
    }
}
