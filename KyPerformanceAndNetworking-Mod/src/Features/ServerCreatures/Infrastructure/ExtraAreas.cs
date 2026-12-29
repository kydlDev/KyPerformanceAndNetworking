// ExtraAreas.cs - A trial: how many more areas could this server keep alive? (OWN-16).

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.ServerCreatures.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.ServerCreatures.Infrastructure;

/// <summary>
///     A trial: how many more areas could this server keep alive? (OWN-16). The places with the most creatures count as
///     if a player stood there, and the log tells how long the frames are, so an owner sees whether his server is
///     strong enough.
/// </summary>
internal static class ExtraAreas
{
    private const float Apart = 400f;
    private const float ReportSeconds = 30f;

    private static readonly AccessTools.FieldRef<ZDOMan, List<ZDO>[]> Sectors =
        AccessTools.FieldRefAccess<ZDOMan, List<ZDO>[]>("m_objectsBySector");

    private static readonly List<float> Frames = new();
    private static List<Vector3> _places = new();
    private static int _number;
    private static float _next;

    /// <summary>The places that count as players now.</summary>
    internal static IEnumerable<Vector3> Places(IEnumerable<Vector3> players)
    {
        int number = ModSettings.ExtraServerAreas.Value;
        if (number != _number)
        {
            _number = number;
            _places = Choose(players, number);
            Frames.Clear();
            ModLog.Info($"ExtraAreas: {_places.Count} extra area(s) of {number} asked for");
        }

        return RuleLog.Decision("ExtraAreas.Places", _places);
    }

    /// <summary>Once per frame while a trial goes on.</summary>
    internal static void Measure(float now)
    {
        if (_places.Count > 0)
        {
            Frames.Add(Time.unscaledDeltaTime * Units.MsPerSecond);
        }

        if (now >= _next && Frames.Count > 0)
        {
            _next = now + ReportSeconds;
            ModLog.Info($"ExtraAreas: {_places.Count} extra area(s), {ServerOwner.Count} creature(s) run here, " +
                        $"{ServerScene.WantedCount} thing(s); a frame takes {Frames.Average():0.0}ms, the longest of " +
                        $"{Frames.Count} took {Frames.Max():0.0}ms");
            Frames.Clear();
        }

        RuleLog.Decision("ExtraAreas.Measure", Frames.Count);
    }

    internal static void Forget()
    {
        RuleLog.Verbose($"ExtraAreas.Forget: {_places.Count} place(s)");
        _places.Clear();
        Frames.Clear();
        _number = 0;
    }

    private static List<Vector3> Choose(IEnumerable<Vector3> players, int number)
    {
        IEnumerable<(float X, float Z, int Creatures)> busy = Sectors(ZDOMan.instance)
            .Where(sector => number > 0 && sector is { Count: > 0 })
            .Select(sector => (sector[0].GetPosition().x, sector[0].GetPosition().z,
                sector.Count(one => ThingKinds.Of(one.GetPrefab()) == ThingKind.Creature)));
        return RuleLog.Decision("ExtraAreas.Choose",
            ServerRules.Busiest(busy, players.Select(one => (one.x, one.z)), number, Apart)
                .Select(one => new Vector3(one.X, 0f, one.Z)).ToList());
    }
}
