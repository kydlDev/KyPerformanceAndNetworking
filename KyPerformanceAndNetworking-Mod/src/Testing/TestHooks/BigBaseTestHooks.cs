// BigBaseTestHooks.cs - the DrakesTestLab hooks of a base with tens of thousands of pieces.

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
        return Pieces.Count(id => ZNetScene.instance.FindInstance(id) == null);
    }

    /// <summary>The pieces of the big base that are objects here now.</summary>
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

    private static List<(string, Vector3, int)> Plan(Vector3 from, int side, int storeys)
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
                if ((column + row) % 3 == 0)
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
                           (prefab == "wood_floor" ? 2.05f : 1f);
            Pieces.Add(SceneTestHooks.Put(prefab, at, height, storey + 1, 0).GetComponent<ZNetView>().GetZDO().m_uid);
            if (i % PerFrame == PerFrame - 1)
            {
                yield return null;
            }
        }

        ModLog.Info($"BigBaseTestHooks.Build: {Pieces.Count} of {_wanted} piece(s) placed");
    }

    private static IEnumerator TakeAway()
    {
        while (Pieces.Count > 0)
        {
            foreach (ZDOID id in Pieces.Skip(Mathf.Max(0, Pieces.Count - PerFrame * 4)).ToList())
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

            Pieces.RemoveRange(Mathf.Max(0, Pieces.Count - PerFrame * 4), Mathf.Min(PerFrame * 4, Pieces.Count));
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
