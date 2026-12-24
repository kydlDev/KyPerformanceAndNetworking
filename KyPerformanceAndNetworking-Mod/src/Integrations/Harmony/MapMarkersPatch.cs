// MapMarkersPatch.cs - The markers of other players on the map move evenly (MOT-08).

using System.Collections.Generic;
using HarmonyLib;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The markers of other players on the map move evenly (MOT-08).</summary>
[HarmonyPatch(typeof(Minimap), "UpdatePlayerPins")]
internal static class MapMarkersPatch
{
    internal static void Postfix(List<Minimap.PinData> ___m_playerPins, List<ZNet.PlayerInfo> ___m_tempPlayerInfo,
        ref bool ___m_pinUpdateRequired)
    {
        ___m_pinUpdateRequired |= MapMarkers.Place(___m_playerPins, ___m_tempPlayerInfo);
        if (RuleLog.Due("MapMarkersPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MapMarkersPatch", RuleLog.DetailSeconds, $"MapMarkersPatch: {___m_playerPins.Count} " +
                                                                    $"marker(s)");
        }
    }
}
