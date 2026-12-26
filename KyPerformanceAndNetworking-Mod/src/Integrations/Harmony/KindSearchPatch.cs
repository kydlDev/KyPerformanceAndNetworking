// KindSearchPatch.cs - Every object of one kind, without going through the whole world (NET-37).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Every object of one kind, without going through the whole world (NET-37).</summary>
[HarmonyPatch(typeof(ZDOMan), nameof(ZDOMan.GetAllZDOsWithPrefabIterative))]
internal static class KindSearchPatch
{
    internal static bool Prefix(ZDOMan __instance, string prefab, List<ZDO> zdos, ref int index, ref bool __result,
        out (bool Follows, int Before) __state)
    {
        __state = (false, zdos.Count);
        bool run = true;
        int place = index;
        try
        {
            bool served = KindSearch.Serve(__instance, prefab.GetStableHashCode(), zdos, ref place, out bool follows);
            __state = (follows, __state.Before);
            run = !served;
            if (served)
            {
                index = place;
                __result = false;
            }
        }
        catch (Exception ex)
        {
            // what was added so far goes: the game looks at the same zones again
            zdos.RemoveRange(__state.Before, zdos.Count - __state.Before);
            ModLog.Warn($"KindSearchPatch: the game searches by itself - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.Kinds, ex);
        }

        if (RuleLog.Due("KindSearchPatch.Prefix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("KindSearchPatch.Prefix", RuleLog.DetailSeconds, $"KindSearchPatch.Prefix: {prefab}, " +
                                                                           $"runs={run}");
        }

        return run;
    }

    internal static void Postfix(ZDOMan __instance, string prefab, List<ZDO> zdos, int index,
        (bool Follows, int Before) __state)
    {
        if (__state.Follows)
        {
            KindSearch.Learn(__instance, prefab.GetStableHashCode(), zdos, __state.Before, index);
        }

        if (RuleLog.Due("KindSearchPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("KindSearchPatch.Postfix", RuleLog.DetailSeconds, $"KindSearchPatch.Postfix: {prefab}, " +
                                                                            $"learns={__state.Follows}");
        }
    }
}
