// MapPointPatch.cs - Notes which points of the map were uncovered (REN-30).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Panels.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Notes which points of the map were uncovered (REN-30).</summary>
[HarmonyPatch(typeof(Minimap), "Explore", typeof(int), typeof(int))]
internal static class MapPointPatch
{
    internal static void Postfix(int x, int y, bool __result)
    {
        if (__result)
        {
            MapFog.Seen(x, y);
        }

        if (RuleLog.Due("MapPointPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MapPointPatch", RuleLog.DetailSeconds, $"MapPointPatch: {x}/{y}, new={__result}");
        }
    }
}
