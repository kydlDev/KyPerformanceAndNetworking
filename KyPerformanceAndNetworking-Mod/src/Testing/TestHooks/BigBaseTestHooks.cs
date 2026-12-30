// BigBaseTestHooks.cs - the DrakesTestLab hooks of a base with tens of thousands of pieces.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks of a base with tens of thousands of pieces, because real bases have that many. Halls of
///     posts, floors and walls stand one above the other. They are placed and taken away over many frames.
/// </summary>
internal static class BigBaseTestHooks
{
    private const float Cell = 2f, Storey = 2.1f, First = 8f;
    private const int PerFrame = 150;
    private const int GonePerFrame = 600;
    private const int WallEvery = 3;
    private const int CellsPerThing = 30;

    // post, floor and wall of each kind of house
    private static readonly string[][] Styles =
    {
        new[] { "wood_pole2", "wood_floor", "woodwall" },
        new[] { "stone_pillar", "stone_floor_2x2", "stone_wall_2x1" },
        new[] { "blackmarble_column_1", "blackmarble_floor", "blackmarble_2x2x1" },
        new[] { "woodiron_pole", "iron_floor_2x2", "iron_wall_2x2" }
    };

    // what people put into their houses, and how high above the floor its middle is; about every third is a light
    private static readonly (string Prefab, float Height)[] Things =
    {
        ("piece_brazierceiling01", 1.9f), ("rug_deer", 0.05f), ("piece_dvergr_lantern", 1.9f), ("piece_chair02", 0.05f),
        ("piece_banner01", 1.9f), ("piece_hoodedlantern", 1.9f), ("piece_table", 0.05f), ("itemstandh", 0.9f),
        ("piece_walltorch", 1.2f), ("piece_chest_wood", 0.05f), ("piece_banner05", 1.9f),
        ("piece_brazierceiling01", 1.9f), ("sign", 1.2f), ("piece_bench01", 0.05f), ("piece_FairylightGarland", 1.9f),
        ("piece_pot1", 0.05f), ("piece_dvergr_lantern", 1.9f), ("rug_wolf", 0.05f), ("piece_cloth_hanging_door", 1.9f),
        ("bed", 0.05f)
    };

    private static readonly List<ZDOID> Pieces = new();
    private static Worker _worker;
    private static int _wanted;
    private static float _since;

    /// Starts to build halls of so many cells in a square. Returns how many pieces there will be.
    [TestHook("KyPerformanceAndNetworking.bigBase")]
    private static int BigBase(int side, int storeys)
    {
        List<(string Prefab, Vector3 At, int Storey)> plan = Plan(SceneTestHooks.PlaceHere(), side, storeys);
        _wanted = plan.Count;
        Work().StartCoroutine(Build(plan));
        return _wanted;
    }

    /// The same halls as a mixed building of wood, stone, black marble and iron. Returns how many pieces there will be.
    [TestHook("KyPerformanceAndNetworking.mixedBase")]
    private static int MixedBase(int side, int storeys)
    {
        List<(string Prefab, Vector3 At, int Storey)> plan = Plan(SceneTestHooks.PlaceHere(), side, storeys)
            .Select((one, i) => (Mixed(one.Prefab, i / 14 + one.Storey), one.At, one.Storey)).ToList();
        List<(string Prefab, Vector3 At, int Storey)> floors = plan.FindAll(one => one.Prefab.Contains("floor"));
        plan.AddRange(floors.Where((_, i) => i % CellsPerThing == 0)
            .Select((one, i) => (Things[i % Things.Length].Prefab, one.At + new Vector3(1f, 0f, 1f), one.Storey)));
        _wanted = plan.Count;
        var kinds = plan.GroupBy(one => one.Prefab).Select(kind => $"{kind.Key} {kind.Count()}").ToList();
        ModLog.Info($"BigBaseTestHooks.MixedBase: {string.Join(", ", kinds)}");
        Work().StartCoroutine(Build(plan));
        return _wanted;
    }

    // about six cells of one kind stand together
    private static string Mixed(string wood, int house)
    {
        string mixed = Styles[house % Styles.Length][Array.IndexOf(Styles[0], wood)];
        return ZNetScene.instance.GetPrefab(mixed) != null ? mixed : wood;
    }

    /// How many pieces of the big base exist in the world.
    [TestHook("KyPerformanceAndNetworking.bigBaseBuilt")]
    private static int Built()
    {
        return Pieces.Count;
    }

    /// How many pieces of the big base are missing here as objects now. 0 when all of it is loaded.
    [TestHook("KyPerformanceAndNetworking.bigBaseMissing")]
    private static int Missing()
    {
        var gone = Pieces.Where(id => ZNetScene.instance.FindInstance(id) == null).ToList();
        if (RuleLog.Due("BigBaseTestHooks.Missing", RuleLog.DetailSeconds))
        {
            int destroyed = gone.Count(id => ZDOMan.instance.GetZDO(id) == null);
            ModLog.Info($"BigBaseTestHooks.Missing: {gone.Count}, {destroyed} of them destroyed, such as " +
                        $"{string.Join("; ", gone.Take(6).Select(Describe))}");
        }

        return gone.Count;
    }

    /// <summary>The pieces of the big base that are objects here now.</summary>
    private static string Describe(ZDOID id)
    {
        ZDO record = ZDOMan.instance.GetZDO(id);
        string text = record == null
            ? "destroyed"
            : $"{ZNetScene.instance.GetPrefab(record.GetPrefab())?.name} at {record.GetPosition()}, " +
              $"{Vector3.Distance(Player.m_localPlayer.transform.position, record.GetPosition()):0} m away";
        ModLog.Verbose($"BigBaseTestHooks.Describe: {text}");
        return text;
    }

    internal static List<GameObject> Objects()
    {
        return Pieces.Select(id => ZNetScene.instance.FindInstance(id)).Where(one => one != null).ToList();
    }

    /// How many pieces fell: they are gone from the world.
    [TestHook("KyPerformanceAndNetworking.bigBaseFallen")]
    private static int Fallen()
    {
        return Pieces.Count(id => ZDOMan.instance.GetZDO(id) == null);
    }

    /// The way back begins: the time runs until the whole base is there.
    [TestHook("KyPerformanceAndNetworking.loadBegins")]
    private static bool LoadBegins()
    {
        _since = Time.realtimeSinceStartup;
        return _since > 0f;
    }

    /// The base is there. Writes how long it took into the file of the comparison and returns the line.
    [TestHook("KyPerformanceAndNetworking.loadEnds")]
    private static string LoadEnds(string scene, string side)
    {
        float seconds = Time.realtimeSinceStartup - _since;
        return MeasureTestHooks.Write($"{scene} (seconds)", side, 1, (seconds, seconds, seconds), 0);
    }

    /// Starts to take the big base away. Returns how many pieces it has.
    [TestHook("KyPerformanceAndNetworking.bigBaseGoes")]
    private static int Goes()
    {
        int count = Pieces.Count;
        Work().StartCoroutine(TakeAway());
        return count;
    }

    private static List<(string Prefab, Vector3 At, int Storey)> Plan(Vector3 from, int side, int storeys)
    {
        var plan = new List<(string, Vector3, int)>();
        for (int storey = 0; storey < storeys; storey++)
        {
            for (int cell = 0; cell < side * side; cell++)
            {
                int column = cell % side, row = cell / side;
                var at = new Vector3(from.x + (column - side / 2) * Cell, 0f, from.z + First + row * Cell);
                plan.Add(("wood_pole2", at, storey));
                plan.Add(("wood_floor", at, storey));
                if ((column + row) % WallEvery == 0)
                {
                    plan.Add(("woodwall", at, storey));
                }
            }
        }

        return plan;
    }

    private static IEnumerator Build(List<(string Prefab, Vector3 At, int Storey)> plan)
    {
        Pieces.Clear();
        for (int i = 0; i < plan.Count; i++)
        {
            (string prefab, Vector3 at, int storey) = plan[i];
            float height = ZoneSystem.instance.GetGroundHeight(at) + storey * Storey +
                           HeightOf(prefab);
            GameObject piece = SceneTestHooks.Put(prefab, at, height, storey + 1, 0);

            // stone would need arches and iron
            if (piece.TryGetComponent(out WearNTear wear))
            {
                wear.m_noSupportWear &= prefab.StartsWith("wood_") || prefab == "woodwall";
            }

            Pieces.Add(piece.GetComponent<ZNetView>().GetZDO().m_uid);
            if (i % PerFrame == PerFrame - 1)
            {
                yield return null;
            }
        }

        ModLog.Info($"BigBaseTestHooks.Build: {Pieces.Count} of {_wanted} piece(s) placed");
    }

    private static float HeightOf(string prefab)
    {
        float thing = Things.FirstOrDefault(one => one.Prefab == prefab).Height;
        float piece = prefab.Contains("floor") ? 2.05f : 1f;
        return thing > 0f ? thing : piece;
    }

    private static IEnumerator TakeAway()
    {
        while (Pieces.Count > 0)
        {
            foreach (ZDOID id in Pieces.Skip(Mathf.Max(0, Pieces.Count - GonePerFrame)).ToList())
            {
                ZDO record = ZDOMan.instance.GetZDO(id);
                GameObject piece = ZNetScene.instance.FindInstance(id);
                record?.SetOwner(ZDOMan.GetSessionID());
                if (piece != null)
                {
                    ZNetScene.instance.Destroy(piece);
                }
                else if (record != null)
                {
                    ZDOMan.instance.DestroyZDO(record);
                }
                else
                {
                    // it fell before
                }
            }

            Pieces.RemoveRange(Mathf.Max(0, Pieces.Count - GonePerFrame), Mathf.Min(GonePerFrame, Pieces.Count));
            yield return null;
        }
    }

    private static Worker Work()
    {
        if (_worker == null)
        {
            _worker = new GameObject("KyPAN big base").AddComponent<Worker>();
        }

        _worker.StopAllCoroutines();
        return _worker;
    }

    private sealed class Worker : MonoBehaviour
    {
    }
}
