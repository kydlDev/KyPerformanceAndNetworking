// PackedRecordsPatch.cs - Records go packed to a side that also has the mod (NET-10).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Records go packed to a side that also has the mod (NET-10). All other messages pass at once.</summary>
[HarmonyPatch(typeof(ZRpc), nameof(ZRpc.Invoke), typeof(string), typeof(object[]))]
internal static class PackedRecordsPatch
{
    internal static bool Prefix(ZRpc __instance, string method, object[] parameters)
    {
        bool run = true;
        try
        {
            run = method != PackedRecords.Records || parameters.Length != 1 || parameters[0] is not ZPackage records ||
                  !PackedRecords.TrySend(__instance, records);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"PackedRecordsPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.Packed, ex);
        }

        if (RuleLog.Due("PackedRecordsPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PackedRecordsPatch", RuleLog.DetailSeconds, $"PackedRecordsPatch: {method}, returns {run}");
        }

        return run;
    }
}
