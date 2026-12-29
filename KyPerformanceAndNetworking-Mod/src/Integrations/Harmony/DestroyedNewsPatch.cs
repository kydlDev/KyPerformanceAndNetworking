// DestroyedNewsPatch.cs - Before an object is forgotten, the server notes who knew it (NET-43).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Before an object is forgotten, the server notes who knew it (NET-43).</summary>
[HarmonyPatch(typeof(ZDOMan), "HandleDestroyedZDO")]
internal static class DestroyedNewsPatch
{
    internal static void Prefix(ZDOMan __instance, ZDOID uid)
    {
        try
        {
            DestroyedNews.Goes(__instance, uid);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"DestroyedNewsPatch: everybody hears of it as usual - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(ConnectionUnits.Destroyed, ex);
        }

        if (RuleLog.Due("DestroyedNewsPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DestroyedNewsPatch", RuleLog.DetailSeconds, $"DestroyedNewsPatch: {uid}");
        }
    }
}
