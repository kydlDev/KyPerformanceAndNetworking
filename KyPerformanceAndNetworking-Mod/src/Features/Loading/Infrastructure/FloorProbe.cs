// FloorProbe.cs - Is something solid under a place? (STR-37)

using KyPerformanceAndNetworking.Features.Loading.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>Is something solid under a place (STR-37)?</summary>
internal static class FloorProbe
{
    private const float Above = 0.5f;
    private const float Reach = 2f;
    private const float Foot = 0.2f;
    private static int _mask;

    /// <summary>He must have stood on something here, and there is nothing now.</summary>
    internal static bool Misses(Vector3 place)
    {
        bool ground = ZoneSystem.instance.GetGroundHeight(place, out float height);
        bool floor = ground && FloorRules.IsOnFloor(place.y, height, ZoneSystem.instance.m_waterLevel);
        bool misses = floor && !IsSolidBelow(place);
        if (RuleLog.Due("FloorProbe.Misses", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FloorProbe.Misses", RuleLog.DetailSeconds, $"FloorProbe.Misses: {place}, ground at " +
                                                                      $"{height:0.0}, returns {misses}");
        }

        return misses;
    }

    // a ball instead of a line: the gap between two boards is no hole
    private static bool IsSolidBelow(Vector3 place)
    {
        _mask = _mask != 0
            ? _mask
            : LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
        bool solid = Physics.SphereCast(place + Vector3.up * Above, Foot, Vector3.down, out RaycastHit _, Reach, _mask,
            QueryTriggerInteraction.Ignore);
        return RuleLog.Decision("FloorProbe.IsSolidBelow", solid);
    }
}
