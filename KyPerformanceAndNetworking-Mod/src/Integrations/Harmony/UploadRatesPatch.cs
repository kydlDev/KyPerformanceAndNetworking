// UploadRatesPatch.cs - Once a frame: is it time to share the upload again? (NET-04)

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Once a frame: is it time to share the upload again? (NET-04)</summary>
[HarmonyPatch(typeof(ZDOMan), "UpdateStats")]
internal static class UploadRatesPatch
{
    internal static void Postfix(float dt)
    {
        try
        {
            UploadRates.Tick();
        }
        catch (Exception ex)
        {
            ModLog.Warn($"UploadRatesPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.Upload, ex);
        }

        if (RuleLog.Due("UploadRatesPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("UploadRatesPatch", RuleLog.DetailSeconds, $"UploadRatesPatch: frame={dt:0.000}s");
        }
    }
}
