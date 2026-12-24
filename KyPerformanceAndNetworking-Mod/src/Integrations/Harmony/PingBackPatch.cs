// PingBackPatch.cs - Counts the answers to the signs of life (NET-23).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Counts the answers to the signs of life (NET-23).</summary>
[HarmonyPatch(typeof(ZRpc), "ReceivePing")]
internal static class PingBackPatch
{
    internal static void Prefix(ZRpc __instance, ZPackage package)
    {
        int start = package.GetPos();
        bool question = package.ReadBool();
        package.SetPos(start);
        if (!question)
        {
            ServerEdits.PingBack(__instance);
        }

        if (RuleLog.Due("PingBackPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PingBackPatch", RuleLog.DetailSeconds, $"PingBackPatch: a question={question}");
        }
    }
}
