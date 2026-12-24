// MapPackPatch.cs - The map in the character file is packed quicker, and only when it changed (SAV-04).

using System;
using HarmonyLib;
using KydlCore.Common;
using System.Collections;
using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Saving.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The map in the character file is packed quicker, and only when it changed (SAV-04).</summary>
[HarmonyPatch(typeof(Minimap), "GetMapData")]
internal static class MapPackPatch
{
    internal static bool Prefix(Minimap __instance, BitArray ___m_explored, BitArray ___m_exploredOthers,
        List<Minimap.PinData> ___m_pins, ref byte[] __result)
    {
        bool run = true;
        try
        {
            if (MapPack.Trusted && !CheckMode.On)
            {
                __result = MapPack.Pack(__instance, ___m_explored, ___m_exploredOthers, ___m_pins);
                run = false;
            }
        }
        catch (Exception ex)
        {
            run = true;
            ModLog.Warn($"MapPackPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(QuietSaveFeature.Map, ex);
        }

        ModLog.Verbose($"MapPackPatch.Prefix: returns {run}");
        return run;
    }

    internal static void Postfix(Minimap __instance, BitArray ___m_explored, BitArray ___m_exploredOthers,
        List<Minimap.PinData> ___m_pins, byte[] __result, bool __runOriginal)
    {
        try
        {
            if (__runOriginal)
            {
                MapPack.Compare(__result, __instance, ___m_explored, ___m_exploredOthers, ___m_pins);
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"MapPackPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(QuietSaveFeature.Map, ex);
        }

        ModLog.Verbose($"MapPackPatch.Postfix: by the game={__runOriginal}, {__result.Length} bytes");
    }
}
