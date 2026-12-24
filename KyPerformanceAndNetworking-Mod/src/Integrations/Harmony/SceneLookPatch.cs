// SceneLookPatch.cs - Leaves out the look at all objects around the player while nothing changed (STR-01).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Leaves out the look at all objects around the player while nothing changed (STR-01).</summary>
[HarmonyPatch(typeof(ZNetScene), "CreateDestroyObjects")]
internal static class SceneLookPatch
{
    internal static bool Prefix()
    {
        bool look = true;
        try
        {
            look = SceneLook.Begin();
        }
        catch (Exception ex)
        {
            ModLog.Warn($"SceneLookPatch: the game looks every time - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(LoadingFeature.Look, ex);
        }

        if (RuleLog.Due("SceneLookPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneLookPatch", RuleLog.DetailSeconds, $"SceneLookPatch: returns {look}");
        }

        return look;
    }

    internal static void Postfix(ZNetScene __instance, bool __runOriginal)
    {
        try
        {
            if (__runOriginal)
            {
                SceneLook.End(__instance);
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"SceneLookPatch: the game looks every time - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(LoadingFeature.Look, ex);
        }

        if (RuleLog.Due("SceneLookPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneLookPatch.Postfix", RuleLog.DetailSeconds, $"SceneLookPatch.Postfix: " +
                                                                           $"looked={__runOriginal}");
        }
    }
}
