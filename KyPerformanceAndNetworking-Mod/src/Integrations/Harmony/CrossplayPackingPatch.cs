// CrossplayPackingPatch.cs - A crossplay connection packs its messages without stopping the game (NET-15).

using System;
using System.Collections.Generic;
using System.Threading;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     A crossplay connection packs its messages without stopping the game (NET-15). The game's thread starts with its
///     first crossplay connection; ours takes over its work there, and gives it back when the feature is switched off.
/// </summary>
[HarmonyPatch(typeof(PlayFabZLibWorkQueue), "WorkerMain")]
internal static class CrossplayPackingPatch
{
    internal static bool Prefix(ManualResetEventSlim ___s_workEvent, object ___m_lock,
        List<PlayFabZLibWorkQueue> ___s_workers)
    {
        bool run = true;
        try
        {
            CrossplayPacking.Work(___s_workEvent, ___m_lock, ___s_workers);
        }
        catch (Exception ex)
        {
            // on this thread nothing of the game may be touched; its own loop simply goes on
            ModLog.Warn($"CrossplayPackingPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
        }

        ModLog.Verbose($"CrossplayPackingPatch: returns {run}");
        return run;
    }
}
