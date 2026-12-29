// WorldPlaces.cs - The villages, ruins and caves of a new world are found with less work (STR-39).

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using SoftReferenceableAssets;
using UnityEngine;
using Random = UnityEngine.Random;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     The villages, ruins and caves of a new world are found with less work (STR-39). When a world is entered for the
///     first time the game tries up to 60,000 spots for each of some 180 kinds of places. The same seed must give the
///     same world for ever, so every number of the dice is taken exactly as the game does; only what cannot change the
///     answer is left out.
/// </summary>
internal static class WorldPlaces
{
    // the game looks at so many heights around a spot
    private const int Heights = 10;

    private static readonly Func<ZoneSystem, AssetID, string, Vector3, float, bool, bool> IsOneNear =
        AccessTools.MethodDelegate<Func<ZoneSystem, AssetID, string, Vector3, float, bool, bool>>(
            AccessTools.Method(typeof(ZoneSystem), "HaveLocationInRange"));

    private static readonly Stopwatch Clock = new();
    private static ZoneSystem.ZoneLocation _kind;
    private static Vector2 _lastPoint;
    private static Heightmap.Biome _lastBiome;
    private static bool _hasLast;
    private static long _asked;
    private static long _spared;

    /// <summary>Seconds the last search for all kinds took, 0 before the first.</summary>
    internal static double LastSeconds { get; private set; }

    /// <summary>The game begins with the next kind.</summary>
    internal static void Begin(ZoneSystem.ZoneLocation kind)
    {
        _kind = kind;
        _hasLast = false;
        if (RuleLog.Due("WorldPlaces.Begin", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WorldPlaces.Begin", RuleLog.DetailSeconds, $"WorldPlaces.Begin: {kind.m_prefab.name}");
        }
    }

    /// <summary>
    ///     The whole search without a frame of waiting between two kinds. The game still draws a picture every tenth of
    ///     a second, as before.
    /// </summary>
    internal static IEnumerator Whole(IEnumerator search)
    {
        Clock.Restart();
        _asked = 0L;
        _spared = 0L;
        try
        {
            while (search.MoveNext())
            {
                if (search.Current is IEnumerator kind)
                {
                    while (kind.MoveNext())
                    {
                        yield return kind.Current;
                    }
                }
                else
                {
                    yield return search.Current;
                }
            }
        }
        finally
        {
            (search as IDisposable)?.Dispose();
            _kind = null;
            LastSeconds = Clock.Elapsed.TotalSeconds;
            ModLog.Info($"Places of the world found in {LastSeconds:0.0} s, {_spared} of {_asked} heights were not " +
                        $"needed");
        }
    }

    /// <summary>Stands where the game asks for the biome of a spot; it is needed again for the height.</summary>
    internal static Heightmap.Biome Biome(WorldGenerator world, Vector3 spot)
    {
        _lastPoint = new Vector2(spot.x, spot.z);
        _lastBiome = world.GetBiome(spot);
        _hasLast = true;
        return RuleLog.Decision("WorldPlaces.Biome", _lastBiome);
    }

    /// <summary>Stands where the game asks for the height of a spot.</summary>
    internal static float Height(WorldGenerator world, float east, float north, out Color ground)
    {
        bool known = _hasLast && _lastPoint.x.Equals(east) && _lastPoint.y.Equals(north);
        float height = known
            ? world.GetBiomeHeight(_lastBiome, east, north, out ground)
            : world.GetHeight(east, north, out ground);
        return RuleLog.Decision("WorldPlaces.Height", height);
    }

    /// <summary>
    ///     Stands where the game asks how uneven the ground around a spot is. Expected outcome: the game's own number,
    ///     or endless when the spot is out anyway; the dice are thrown just as often.
    /// </summary>
    internal static void Unevenness(WorldGenerator world, Vector3 middle, float radius, out float metres,
        out Vector3 slope)
    {
        // nobody who looks for places reads the direction
        slope = Vector3.zero;
        bool taken = _kind.m_minDistanceFromSimilar > 0f && IsOneNear(ZoneSystem.instance, _kind.m_prefab.m_assetID,
            _kind.m_group, middle, _kind.m_minDistanceFromSimilar, false);
        var span = new HeightSpan();
        bool isOut = taken;
        for (int i = 0; i < Heights; i++)
        {
            Vector2 aside = Random.insideUnitCircle * radius;
            if (!isOut)
            {
                Vector3 at = middle + new Vector3(aside.x, 0f, aside.y);
                isOut = span.Add(world.GetHeight(at.x, at.z), _kind.m_maxTerrainDelta);
            }
        }

        metres = isOut ? float.PositiveInfinity : span.Metres;
        _asked += Heights;
        _spared += Heights - span.Count;
        PlaceModelUnits.World.Counter.Count(span.Count == Heights);
        if (RuleLog.Due("WorldPlaces.Unevenness", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WorldPlaces.Unevenness", RuleLog.DetailSeconds, $"WorldPlaces.Unevenness: taken={taken}, " +
                                                                           $"{span.Count} height(s), {metres:0.0} m");
        }
    }

    /// <summary>
    ///     Puts our three questions in the place of the game's. Expected outcome: an error when this version of the
    ///     game asks in another way; then everything stays as it is.
    /// </summary>
    internal static List<CodeInstruction> Replace(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        Type world = typeof(WorldGenerator);
        var ways = new (MethodInfo Game, string Own, int Times)[]
        {
            (AccessTools.Method(world, "GetBiome", new[] { typeof(Vector3) }), nameof(Biome), 1),
            (AccessTools.Method(world, "GetHeight",
                new[] { typeof(float), typeof(float), typeof(Color).MakeByRefType() }), nameof(Height), 2),
            (AccessTools.Method(world, "GetTerrainDelta"), nameof(Unevenness), 1)
        };
        foreach ((MethodInfo game, string own, int times) in ways)
        {
            var places = code.Where(one => one.Calls(game)).ToList();
            if (places.Count != times)
            {
                throw new InvalidOperationException($"{game.Name}: expected {times} place(s), found {places.Count}");
            }

            places.ForEach(one =>
            {
                one.opcode = OpCodes.Call;
                one.operand = AccessTools.Method(typeof(WorldPlaces), own);
            });
        }

        ModLog.Verbose($"WorldPlaces.Replace: {ways.Length} question(s) in {code.Count} instruction(s)");
        return code;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"WorldPlaces.Forget: the last search took {LastSeconds:0.0}s");
        _hasLast = false;
    }
}
