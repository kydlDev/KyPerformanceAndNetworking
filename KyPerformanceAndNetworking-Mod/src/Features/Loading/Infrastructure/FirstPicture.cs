// FirstPicture.cs - Behind a loading screen the large pieces he will see come first (STR-31).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     Behind a loading screen the large pieces he will see come first (STR-31), so the houses behind the nearest wall
///     stand there when the screen goes away. They are a part of the nearest twenty thousand, not on top of them: what
///     is hidden inside of walls comes right afterwards. The floor under him is waited for as before.
/// </summary>
internal static class FirstPicture
{
    // the rest of the twenty thousand is for what stands right around him
    private const int Most = 8000;

    // the records of a far part come while the screen is up; then it is worth to look again
    private const int WorthIt = 2000;
    private const float SmallestHalf = 0.4f;
    private const float EyeHeight = 1.7f;

    private static readonly Dictionary<int, float> Halves = new();
    private static readonly Panorama Picture = new();
    private static readonly List<ZDO> Pieces = new();
    private static int _lifted;
    private static int _looked;

    /// <summary>Off only for a comparison: then only the distance counts.</summary>
    internal static bool On { get; set; } = true;

    /// <summary>Is told the pieces that will be seen; null when nobody asks (REN-36).</summary>
    internal static Action<List<ZDO>> IsSeen { get; set; }

    /// <summary>Is this piece shown as a part of a far model first? Then its object can wait (REN-36).</summary>
    internal static Func<ZDO, Vector3, bool> IsModel { get; set; }

    /// <summary>Records that are only a mesh; null when there are none (REN-36).</summary>
    internal static Func<IEnumerable<ZDO>> Held { get; set; }

    /// <summary>Another place.</summary>
    internal static void Clear()
    {
        if (RuleLog.Due("FirstPicture.Clear", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FirstPicture.Clear", RuleLog.DetailSeconds, $"FirstPicture.Clear: {_lifted} came first");
        }

        _lifted = 0;
        _looked = 0;
        Pieces.Clear();
    }

    /// <summary>What will be seen comes before everything else.</summary>
    /// <param name="book">What waits.</param>
    /// <param name="front">What is created next, in this order.</param>
    /// <param name="player">Where he will stand.</param>
    internal static void Lift(WaitBook<ZDO> book, List<ZDO> front, Vector3 player)
    {
        List<ZDO> held = Held == null ? new List<ZDO>() : new List<ZDO>(Held());
        int waiting = book.Count + front.Count + held.Count;
        if (!On || _lifted >= Most || waiting < _looked + WorthIt)
        {
            RuleLog.Verbose($"FirstPicture.Lift: on={On}, {_lifted} came first, {waiting} wait: nothing to do");
            return;
        }

        var watch = Stopwatch.StartNew();
        _looked = waiting;
        Picture.Clear();
        Pieces.Clear();
        Vector3 eye = player + Vector3.up * EyeHeight;
        front.ForEach(record => Look(record, eye));
        book.Each(record => Look(record, eye));
        held.ForEach(record => Look(record, eye));
        var first = new List<ZDO>();
        Picture.Seen(Most - _lifted).ForEach(one => first.Add(Pieces[one]));
        _lifted += first.Count;
        IsSeen?.Invoke(first);
        int models = first.RemoveAll(record => IsModel != null && IsModel(record, eye));
        var chosen = new HashSet<ZDO>(first, new SameRecord());
        front.RemoveAll(chosen.Contains);
        book.Lift(chosen.Contains, new List<ZDO>());
        front.InsertRange(0, first);
        ModLog.Info($"First picture: {first.Count + models} of {Pieces.Count} large pieces will be seen, {models} of " +
                    $"them as models, found in {watch.Elapsed.TotalMilliseconds:0} ms.");
        Pieces.Clear();
    }

    // solid things and what is seen from afar; an animal or a chest would come before its floor
    private static void Look(ZDO record, Vector3 eye)
    {
        bool stands = !record.Created && record.IsValid() && (record.Type == ZDO.ObjectType.Solid || record.Distant);
        float half = stands ? HalfOf(record.GetPrefab()) : 0f;
        if (half >= SmallestHalf)
        {
            Vector3 way = record.GetPosition() - eye;
            Pieces.Add(record);
            Picture.Add(way.x, way.y, way.z, half);
        }

        if (RuleLog.Due("FirstPicture.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FirstPicture.Look", RuleLog.DetailSeconds, $"FirstPicture.Look: half={half:0.0} m, " +
                                                                      $"{Pieces.Count} piece(s)");
        }
    }

    // a wall is thin: the two longer sides say how much of the picture it takes
    private static float HalfOf(int kind)
    {
        if (!Halves.TryGetValue(kind, out float half))
        {
            GameObject template = ZNetScene.instance.GetPrefab(kind);
            if (template != null)
            {
                foreach (MeshFilter part in template.GetComponentsInChildren<MeshFilter>(true))
                {
                    Vector3 size = part.sharedMesh != null
                        ? Vector3.Scale(part.sharedMesh.bounds.extents, part.transform.lossyScale)
                        : Vector3.zero;
                    float east = Mathf.Abs(size.x);
                    float up = Mathf.Abs(size.y);
                    float north = Mathf.Abs(size.z);
                    half = Mathf.Max(half, (east + up + north - Mathf.Min(east, up, north)) * Units.Half);
                }

                Halves[kind] = half;
            }
        }

        return RuleLog.Decision("FirstPicture.HalfOf", half);
    }
}
