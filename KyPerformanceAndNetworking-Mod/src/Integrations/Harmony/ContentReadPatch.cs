// ContentReadPatch.cs - A chest reads its content again only when it changed (SIM-18).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Stations.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A chest reads its content again only when it changed (SIM-18).</summary>
/// <remarks>In check mode the game reads it anyway, and the content before and after must be the same.</remarks>
[HarmonyPatch(typeof(Container), "Load")]
internal static class ContentReadPatch
{
    internal static bool Prefix(Container __instance, ref bool __result, out (byte[] Stored, byte[] Before) __state)
    {
        bool run;
        __state = (null, null);
        try
        {
            bool same = ContentMemory.IsUpToDate(__instance, out byte[] stored);
            bool check = same && CheckMode.On;
            __state = (stored, check ? ContentMemory.Pack(__instance) : null);
            __result = same;
            run = !same || check;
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

    internal static void Postfix(Container __instance, bool __result, (byte[] Stored, byte[] Before) __state,
        bool __runOriginal)
    {
        bool read = __result && __state.Stored != null;
        if (read)
        {
            ContentMemory.Remember(__instance, __state.Stored);
        }

        if (__state.Before != null && CheckMode.CanCompare(StationsFeature.Contents, __runOriginal))
        {
            StationsFeature.Contents.Compare(ContentMemory.IsStill(__instance, __state.Before),
                $"{__instance.name}, {__state.Stored?.Length ?? 0} bytes stored");
        }

        if (RuleLog.Due("ContentReadPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ContentReadPatch.Postfix", RuleLog.DetailSeconds, $"ContentReadPatch.Postfix: read={read}");
        }
    }
}
