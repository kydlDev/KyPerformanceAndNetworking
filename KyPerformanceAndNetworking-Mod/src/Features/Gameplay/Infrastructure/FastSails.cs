// FastSails.cs - Sails pull stronger while the land ahead is ready (EXT-04).

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Gameplay.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

/// <summary>Sails pull stronger while the land ahead is ready (EXT-04). Each ship has a pace of its own.</summary>
internal static class FastSails
{
    private const float AheadMetres = 96f;
    private static readonly Dictionary<Ship, ShipPace> Paces = new();

    internal static Vector3 Pull(Ship ship, Vector3 usual, float seconds)
    {
        if (!Paces.TryGetValue(ship, out ShipPace pace))
        {
            Paces.Keys.Where(one => one == null).ToList().ForEach(one => Paces.Remove(one));
            Paces[ship] = pace = new ShipPace();
        }

        Vector3 ahead = ship.transform.position + ship.transform.forward * AheadMetres;
        bool ready = ServerChoice.Allows && ZoneSystem.instance.IsZoneLoaded(ahead);
        float factor = pace.Next(ready, seconds);
        PlayUnits.Ships.Counter.Count(factor > 1f);
        return RuleLog.Decision("FastSails.Pull", usual * factor);
    }

    internal static void Forget()
    {
        RuleLog.Decision("FastSails.Forget", Paces.Count);
        Paces.Clear();
    }
}
