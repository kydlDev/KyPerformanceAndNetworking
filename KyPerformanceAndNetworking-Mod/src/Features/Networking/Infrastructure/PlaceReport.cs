// PlaceReport.cs - After a portal the server hears at once where the player is (NET-29).

using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>After a portal the server hears at once where the player is (NET-29). Works with any server.</summary>
internal static class PlaceReport
{
    // the game's own time between two reports
    private const float GameSeconds = 2f;
    private static Vector3 _told;

    /// <summary>Expected outcome: the clock of the game's report, already run out when the player jumped.</summary>
    internal static float Clock(float clock, float step, Vector3 place)
    {
        bool now = PlaceNews.TellsNow(Vector3.Distance(place, _told));
        float result = now ? GameSeconds : clock;
        if (result + step >= GameSeconds)
        {
            _told = place;
        }

        NetworkingFeature.Place.Counter.Count(now);
        if (RuleLog.Due("PlaceReport.Clock", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PlaceReport.Clock", RuleLog.DetailSeconds, $"PlaceReport.Clock: now={now}, returns " +
                                                                      $"{result:0.00}");
        }

        return result;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"PlaceReport.Forget: told {_told}");
        _told = Vector3.zero;
    }
}
