// FloorBelow.cs - Is something built under a thing that lies below the ground? (FIX-01)

using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

/// <summary>
///     Is something built under a thing that lies below the ground (FIX-01)? Only building pieces and ships count: what
///     is really buried, or lies under rock, still comes up.
/// </summary>
internal static class FloorBelow
{
    private const float Above = 0.3f;
    private const float Reach = 2f;
    private static readonly RaycastHit[] Hits = new RaycastHit[16];
    private static int _mask;

    internal static bool Holds(Transform thing, float metresBelow)
    {
        Vector3 place = thing.position;
        bool below = place.y < ZoneSystem.instance.GetGroundHeight(place) - metresBelow;
        bool holds = below && SomethingElse(thing, place);
        FixesFeature.Floors.Counter.Count(holds);
        if (RuleLog.Due("FloorBelow.Holds", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FloorBelow.Holds", RuleLog.DetailSeconds,
                $"FloorBelow.Holds: {thing.name}, below the ground={below}, returns {holds}");
        }

        return holds;
    }

    // a cart or a ship is on one of these layers itself, and it does not carry itself
    private static bool SomethingElse(Transform thing, Vector3 place)
    {
        int count = Physics.RaycastNonAlloc(place + Vector3.up * Above, Vector3.down, Hits, Reach, Mask(),
            QueryTriggerInteraction.Ignore);
        bool found = false;
        for (int i = 0; i < count && !found; i++)
        {
            found = !Hits[i].transform.IsChildOf(thing);
        }

        if (RuleLog.Due("FloorBelow.SomethingElse", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FloorBelow.SomethingElse", RuleLog.DetailSeconds,
                $"FloorBelow.SomethingElse: {count} hit(s), returns {found}");
        }

        return found;
    }

    private static int Mask()
    {
        _mask = _mask != 0 ? _mask : LayerMask.GetMask("piece", "vehicle");
        if (RuleLog.Due("FloorBelow.Mask", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FloorBelow.Mask", RuleLog.DetailSeconds, $"FloorBelow.Mask: returns {_mask}");
        }

        return _mask;
    }
}
