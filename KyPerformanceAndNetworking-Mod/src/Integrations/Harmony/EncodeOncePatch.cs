// EncodeOncePatch.cs - A record is turned into bytes only once for all players (NET-08).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A record is turned into bytes only once for all players (NET-08).</summary>
[HarmonyPatch(typeof(ZDO), nameof(ZDO.Serialize))]
internal static class EncodeOncePatch
{
    internal static bool Prefix(ZDO __instance, ZPackage pkg)
    {
        bool run = true;
        try
        {
            // in check mode the game writes every time, and both are compared
            run = CheckMode.On || !EncodeOnce.Use(__instance, pkg);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"EncodeOncePatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.Encoding, ex);
            pkg.Clear();
        }

        if (RuleLog.Due("EncodeOncePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EncodeOncePatch", RuleLog.DetailSeconds, $"EncodeOncePatch: the game's method runs={run}");
        }

        return run;
    }

    internal static void Postfix(ZDO __instance, ZPackage pkg, bool __runOriginal)
    {
        try
        {
            if (__runOriginal)
            {
                EncodeOnce.Keep(__instance, pkg);
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"EncodeOncePatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.Encoding, ex);
        }

        if (RuleLog.Due("EncodeOncePatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EncodeOncePatch.Postfix", RuleLog.DetailSeconds,
                $"EncodeOncePatch.Postfix: the game wrote it={__runOriginal}");
        }
    }
}
