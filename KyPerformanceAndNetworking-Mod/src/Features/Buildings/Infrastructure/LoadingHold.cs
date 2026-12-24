// LoadingHold.cs - A piece does not fall while the things that carry it are still loading (SIM-01).

using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

/// <summary>
///     A piece does not fall while the things that carry it are still loading (SIM-01). The game waits 30 s after a
///     piece was loaded and then breaks it when it finds nothing under it. On a slow PC or line the rest of the house
///     can come later.
/// </summary>
internal static class LoadingHold
{
    // the game's own wait and a minute on top; after that nothing is held any more
    private const float LongestAge = 90f;
    private const float AskAgain = 1f;

    private static readonly Dictionary<Vector2s, (float At, bool Ready)> Zones = new();

    /// <summary>
    ///     Expected outcome: true when the piece must not fall yet. A piece that somebody has just placed is never
    ///     held.
    /// </summary>
    internal static bool Holds(WearNTear piece, float createdAt)
    {
        bool young = createdAt >= 0f && Time.time - createdAt < LongestAge;
        bool loading = young && !IsReady(piece.transform.position);

        // in check mode nothing is held, but the number shows what the game would have broken
        BuildingsFeature.Hold.Counter.Count(loading);
        ModLog.Verbose($"LoadingHold.Holds: {piece.name} has no support, young={young}, still loading={loading}");
        return loading && !CheckMode.On;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"LoadingHold.Forget: {Zones.Count} zone(s)");
        Zones.Clear();
    }

    // the zone with its ground, and an object for every record in it
    private static bool IsReady(Vector3 place)
    {
        Vector2s zone = ZoneSystem.GetZone(place);
        bool known = Zones.TryGetValue(zone, out (float At, bool Ready) last) && Time.time - last.At < AskAgain;
        if (!known)
        {
            last = (Time.time, ZoneSystem.instance.IsZoneLoaded(place) && ZNetScene.instance.IsAreaReady(place));
            Zones[zone] = last;
        }

        if (RuleLog.Due("LoadingHold.IsReady", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LoadingHold.IsReady", RuleLog.DetailSeconds, $"LoadingHold.IsReady: {zone.x}/{zone.y}, " +
                                                                        $"known={known}, returns {last.Ready}");
        }

        return last.Ready;
    }
}
