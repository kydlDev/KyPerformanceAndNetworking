// FarView.cs - Trees and buildings beyond the land that the game makes (REN-18).

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.FarView.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.FarView.Infrastructure;

/// <summary>
///     Trees and buildings beyond the land that the game makes (REN-18). They are drawn from the records that this PC
///     has: a host knows the whole visited world, a guest what he has seen since he joined. So a felled tree is gone
///     there as well. A zone that comes into reach keeps its far picture until the real things stand there.
/// </summary>
internal static class FarView
{
    private const float LookSeconds = 1f;
    private const int MostCopies = 40000;
    private const double GuessSeconds = 0.0005d;

    // eight zones are about half a kilometre
    private const int Outer = 8;

    private static readonly AccessTools.FieldRef<ZDOMan, List<ZDO>[]> Sectors =
        AccessTools.FieldRefAccess<ZDOMan, List<ZDO>[]>("m_objectsBySector");

    private static readonly Dictionary<Vector2s, FarZone> Zones = new();
    private static readonly Queue<Vector2s> Waiting = new();
    private static SeedForest _guess;
    private static float _next;

    internal static string Text => $"{Zones.Count} far zone(s), {Zones.Values.Sum(one => one.Copies)} copies";

    internal static void Round(float now)
    {
        bool works = Utils.GetMainCamera() != null && ZDOMan.instance != null && !SpareTime.Loading;
        if (works && now >= _next)
        {
            _next = now + LookSeconds;
            Look(ZoneSystem.GetZone(ZNet.instance.GetReferencePosition()));
        }

        int orders = works ? Work() : 0;
        FarViewFeature.Far.Counter.Count(orders > 0);
        if (RuleLog.Due("FarView.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarView.Round", RuleLog.DetailSeconds, $"FarView.Round: {Text}, {orders} order(s)");
        }
    }

    private static int Work()
    {
        // one zone in a frame: a city has thousands of records
        if (_guess != null)
        {
            Guess();
        }
        else if (Waiting.Count > 0)
        {
            Make(Waiting.Dequeue());
        }
        else
        {
            // everything in reach is there
        }

        return RuleLog.Decision("FarView.Work", Zones.Values.Sum(one => one.Draw()));
    }

    internal static void Forget()
    {
        ModLog.Verbose($"FarView.Forget: {Text}");
        Zones.Clear();
        Waiting.Clear();
        _guess = null;
        FarKinds.Forget();
        _next = 0f;
    }

    private static void Look(Vector2s here)
    {
        int inner = ZNet.instance.GetSyncedSimulationDistance().TotalSimulationDistance;
        var wanted = FarRings.Around(here.x, here.y, inner, Outer).Select(one => new Vector2s(one.X, one.Y)).ToList();
        var set = new HashSet<Vector2s>(wanted);
        foreach (Vector2s zone in Zones.Keys.Where(one => !set.Contains(one)).ToList())
        {
            Leave(zone, here, inner);
        }

        foreach (Vector2s zone in Zones.Where(one => set.Contains(one.Key) && one.Value.IsOutdated)
                     .Select(one => one.Key).ToList())
        {
            Zones.Remove(zone);
        }

        Waiting.Clear();
        int copies = Zones.Values.Sum(one => one.Copies);
        foreach (Vector2s zone in
                 wanted.Where(one => copies < MostCopies && !Zones.ContainsKey(one) && !IsGuessed(one)))
        {
            Waiting.Enqueue(zone);
        }

        RuleLog.Decision("FarView.Look", Waiting.Count);
    }

    private static void Leave(Vector2s zone, Vector2s here, int inner)
    {
        FarZone one = Zones[zone];
        bool near = Mathf.Max(Mathf.Abs(zone.x - here.x), Mathf.Abs(zone.y - here.y)) <= inner;
        one.Since = one.Since < 0d ? Time.timeAsDouble : one.Since;
        bool stays = near && FarRings.Stays(one.Missing(), Time.timeAsDouble - one.Since);
        if (!stays)
        {
            Zones.Remove(zone);
        }

        RuleLog.Decision("FarView.Leave", stays);
    }

    private static bool IsGuessed(Vector2s zone)
    {
        return RuleLog.Decision("FarView.IsGuessed", _guess != null && _guess.Zone == zone);
    }

    // half a millisecond in a frame, whole kinds of trees
    private static void Guess()
    {
        double end = Time.realtimeSinceStartupAsDouble + GuessSeconds;
        bool more = true;
        while (more && Time.realtimeSinceStartupAsDouble < end)
        {
            more = _guess.Step();
        }

        if (!more)
        {
            Zones[_guess.Zone] = new FarZone(_guess);
            SeedForestFeature.Unvisited.Counter.Count(true);
            _guess = null;
        }

        RuleLog.Decision("FarView.Guess", more);
    }

    private static void Make(Vector2s zone)
    {
        // a guest does not know where somebody has been, so for him nothing is guessed
        if (SeedForest.IsOn && ZNet.instance.IsServer() && !SeedForest.IsMade(zone))
        {
            _guess = new SeedForest(zone);
        }
        else
        {
            List<ZDO> records = Sectors(ZDOMan.instance)[ZoneSystem.SectorToIndex(zone).Sector];
            Zones[zone] = new FarZone(ZoneSystem.GetZonePos(zone), records ?? new List<ZDO>());
        }

        RuleLog.Decision("FarView.Make", Zones.Count);
    }
}
