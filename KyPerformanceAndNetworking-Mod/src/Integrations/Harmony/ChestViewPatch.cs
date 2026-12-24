// ChestViewPatch.cs - Every chest opens at its first row (FIX-23).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     Every chest opens at its first row (FIX-23). The game remembers that only when you walk away from a chest, not
///     when you close it with a key.
/// </summary>
[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.Show))]
internal static class ChestViewPatch
{
    internal static void Postfix(ref bool ___m_firstContainerUpdate)
    {
        FixesFeature.Chests.Counter.Count(!___m_firstContainerUpdate);
        ModLog.Verbose($"ChestViewPatch: was already right={___m_firstContainerUpdate}");
        ___m_firstContainerUpdate = true;
    }
}
