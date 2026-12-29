// OwnFieldsPatch.cs - Things with values of their own are read without a search through every field (C09).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Things with values of their own are read without a search through every field (C09).</summary>
[HarmonyPatch(typeof(ZNetView), nameof(ZNetView.LoadFields))]
internal static class OwnFieldsPatch
{
    internal static bool Prefix(ZNetView __instance)
    {
        bool gameToo = false;
        try
        {
            OwnFields.Read(__instance);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"OwnFieldsPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(KeptFieldsFeature.Fields, ex);
            gameToo = !gameToo;
        }

        return RuleLog.Decision("OwnFieldsPatch", gameToo);
    }
}
