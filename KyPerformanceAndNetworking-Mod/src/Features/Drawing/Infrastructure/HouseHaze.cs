// HouseHaze.cs - The haze of a storm stays out of houses (REN-29).

using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     The haze of a storm stays out of houses (REN-29). The game's own shelter decides. Dungeons and caves keep their
///     dark air, and the mist of the Mistlands is something else and not touched.
/// </summary>
internal static class HouseHaze
{
    private static float _cleared;

    /// <summary>The game has just set the haze of the weather.</summary>
    /// <param name="seconds">The time since it did so before.</param>
    internal static void Clear(float seconds)
    {
        Player player = Player.m_localPlayer;
        bool inHouse = player != null && player.InShelter() && !player.InInterior();
        _cleared = RoomHaze.Next(_cleared, inHouse, seconds);
        float weather = RenderSettings.fogDensity;
        float density = RoomHaze.Density(weather, _cleared);
        if (density < weather)
        {
            RenderSettings.fogDensity = density;
        }

        DrawingFeature.HazeInHouses.Counter.Count(density < weather);
        if (RuleLog.Due("HouseHaze.Clear", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HouseHaze.Clear", RuleLog.DetailSeconds, $"HouseHaze.Clear: in a house={inHouse}, haze " +
                                                                    $"{weather:0.000} -> {density:0.000}");
        }
    }

    /// <summary>The haze is the game's again; the game sets it anew in its next step.</summary>
    internal static void Forget()
    {
        ModLog.Verbose($"HouseHaze.Forget: was cleared {_cleared:0.00}");
        _cleared = 0f;
    }
}
