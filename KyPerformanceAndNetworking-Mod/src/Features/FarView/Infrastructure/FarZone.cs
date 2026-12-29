// FarZone.cs - The trees and buildings of one far zone as copies (REN-18).

using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Features.FarView.Infrastructure;

/// <summary>The trees and buildings of one far zone as copies (REN-18), drawn with one order for each model.</summary>
internal sealed class FarZone
{
    private const int MostInOneOrder = 511;
    private const float ZoneHeight = 400f;
    private readonly Bounds _box;
    private readonly List<(FarKinds.Part Part, Matrix4x4[] Places)> _groups = new();
    private readonly SeedForest _guess;
    private readonly List<ZDO> _records;

    internal FarZone(Vector3 middle, List<ZDO> records)
    {
        _records = records.Where(one => FarKinds.Of(one.GetPrefab()).Count > 0).ToList();
        _box = new Bounds(middle, new Vector3(96f, ZoneHeight, 96f));
        Copies = Fill(_records.Select(one =>
            (one.GetPrefab(), Matrix4x4.TRS(one.GetPosition(), one.GetRotation(), ScaleOf(one)))));
        RuleLog.Verbose($"FarZone: {_records.Count} thing(s), {_groups.Count} model(s)");
    }

    /// <summary>Land that nobody has visited: its trees are guessed.</summary>
    internal FarZone(SeedForest guess)
    {
        _guess = guess;
        _records = new List<ZDO>();
        _box = new Bounds(ZoneSystem.GetZonePos(guess.Zone), new Vector3(96f, ZoneHeight, 96f));
        Copies = Fill(guess.Trees);
        RuleLog.Verbose($"FarZone: {guess.Trees.Count} guessed tree(s), {_groups.Count} model(s)");
    }

    /// <summary>Its trees were guessed, and now somebody was there and the real ones are known.</summary>
    internal bool IsOutdated => _guess != null && SeedForest.IsMade(_guess.Zone);

    internal int Copies { get; }

    /// <summary>When it came into the reach of the game; negative while it is outside.</summary>
    internal double Since { get; set; } = -1d;

    private int Fill(IEnumerable<(int Kind, Matrix4x4 At)> things)
    {
        var places = new Dictionary<FarKinds.Part, List<Matrix4x4>>();
        foreach ((int kind, Matrix4x4 at) in things)
        {
            foreach (FarKinds.Part part in FarKinds.Of(kind))
            {
                if (!places.TryGetValue(part, out List<Matrix4x4> all))
                {
                    places[part] = all = new List<Matrix4x4>();
                }

                all.Add(at * part.At);
            }
        }

        _groups.AddRange(places.Select(one => (one.Key, one.Value.ToArray())));
        return RuleLog.Decision("FarZone.Fill", _groups.Sum(one => one.Places.Length));
    }

    /// <summary>Things of it that the game has not made yet.</summary>
    internal int Missing()
    {
        return RuleLog.Decision("FarZone.Missing", _guess != null && !SeedForest.IsMade(_guess.Zone)
            ? 1
            : _records.Count(one => one.IsValid() && !one.Created));
    }

    internal int Draw()
    {
        int orders = 0;
        foreach ((FarKinds.Part part, Matrix4x4[] places) in _groups)
        {
            var look = new RenderParams(part.Material)
            {
                layer = part.Layer,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
                worldBounds = _box
            };
            for (int from = 0; from < places.Length; from += MostInOneOrder)
            {
                Graphics.RenderMeshInstanced(look, part.Mesh, part.SubMesh, places,
                    Mathf.Min(MostInOneOrder, places.Length - from), from);
                orders++;
            }
        }

        return RuleLog.Decision("FarZone.Draw", orders);
    }

    // the game writes the size of a tree as one number or as three
    private static Vector3 ScaleOf(ZDO record)
    {
        float one = record.GetFloat(ZDOVars.s_scaleScalarHash, 1f);
        return RuleLog.Decision("FarZone.ScaleOf", record.GetVec3(ZDOVars.s_scaleHash, Vector3.one * one));
    }
}
