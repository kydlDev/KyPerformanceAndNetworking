// ContentReadPatch.cs - A chest reads its content again only when it changed (SIM-18).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Stations.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A chest reads its content again only when it changed (SIM-18).</summary>
[HarmonyPatch(typeof(Container), "Load")]
internal static class ContentReadPatch
{
    internal static bool Prefix(Container __instance, ref bool __result, out byte[] __state)
    {
        bool run;
        __state = null;
        try
        {
            bool same = ContentMemory.IsUpToDate(__instance, out __state);
            __result = same;
            run = !same;
        }
        catch (Exception ex)
        {
            ModLog.Warn($"ContentReadPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(StationsFeature.Contents, ex);
            run = !LifecycleRules.IsAttached(StationsFeature.Contents.State);
        }

        if (RuleLog.Due("ContentReadPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ContentReadPatch", RuleLog.DetailSeconds, $"ContentReadPatch: the game's method runs={run}");
        }

        return run;
    }

    internal static void Postfix(Container __instance, bool __result, byte[] __state)
    {
        bool read = __result && __state != null;
        if (read)
        {
            ContentMemory.Remember(__instance, __state);
        }

        if (RuleLog.Due("ContentReadPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ContentReadPatch.Postfix", RuleLog.DetailSeconds, $"ContentReadPatch.Postfix: read={read}");
        }
    }
}
