// DepositHealthPatch.cs - The health of all parts of a deposit is only read again when it changed (EXT-01).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Mining.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The health of all parts of a deposit is only read again when it changed (EXT-01).</summary>
[HarmonyPatch(typeof(MineRock5), "LoadHealth")]
internal static class DepositHealthPatch
{
    internal static bool Prefix(ZNetView ___m_nview, uint ___m_lastDataRevision)
    {
        bool run = true;
        try
        {
            run = ___m_nview.GetZDO().DataRevision != ___m_lastDataRevision;
            MiningFeature.Reading.Counter.Count(run);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"DepositHealthPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MiningFeature.Reading, ex);
        }

        if (RuleLog.Due("DepositHealthPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DepositHealthPatch", RuleLog.DetailSeconds, $"DepositHealthPatch: returns {run}");
        }

        return run;
    }
}
