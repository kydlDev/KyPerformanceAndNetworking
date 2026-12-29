// ServerRules.cs - Which creatures the server takes, and which it gives away (OWN-14).

using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.ServerCreatures.Domain;

/// <summary>Which creatures the server takes, and which it gives away (OWN-14).</summary>
internal static class ServerRules
{
    /// <summary>A creature that was given to a player stays there for so long.</summary>
    internal const double StaySeconds = 30d;

    /// <summary>Only a calm one, and only when the server has made it and the ground around it.</summary>
    /// <param name="calm">It hunts nobody and is not alarmed.</param>
    /// <param name="ready">Its body, the ground and what stands around it are there.</param>
    /// <param name="sinceGiven">Seconds since the server gave it away.</param>
    internal static bool Takes(bool calm, bool ready, double sinceGiven)
    {
        return RuleLog.Decision("ServerRules.Takes", calm && ready && sinceGiven > StaySeconds);
    }

    /// <summary>
    ///     Places for the trial with extra areas (OWN-16): those with the most creatures, none near another one.
    /// </summary>
    internal static List<(float X, float Z)> Busiest(IEnumerable<(float X, float Z, int Creatures)> places,
        IEnumerable<(float X, float Z)> players, int most, float apart)
    {
        var taken = players.ToList();
        int before = taken.Count;
        foreach ((float x, float z, int creatures) in places.OrderByDescending(one => one.Creatures))
        {
            bool alone = taken.TrueForAll(one => IsFar(one.X - x, one.Z - z, apart));
            if (creatures > 0 && alone && taken.Count - before < most)
            {
                taken.Add((x, z));
            }
        }

        return RuleLog.Decision("ServerRules.Busiest", taken.Skip(before).ToList());
    }

    private static bool IsFar(float x, float z, float apart)
    {
        return RuleLog.Decision("ServerRules.IsFar", x * x + z * z >= apart * apart);
    }
}
