// ModelTestHooks.cs - the DrakesTestLab hook that counts the points of building pieces at every distance.

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hook that counts the points of building pieces (REN-02): how much smaller do blocks get when they
///     are made of the models the game shows from farther away?
/// </summary>
internal static class ModelTestHooks
{
    private const int Shown = 45;
    private static readonly float[] Distances = { 1f, 25f, 50f, 80f, 120f, 180f };

    /// How many points have all plain pieces here, seen from 1 to 180 metres away? The log has the kinds.
    [TestHook("KyPerformanceAndNetworking.modelPoints")]
    private static string ModelPointsHere()
    {
        float tangent = Mathf.Tan(Utils.GetMainCamera().fieldOfView * 0.5f * Mathf.Deg2Rad);
        var counts = new Dictionary<string, (int Pieces, long[] Points)>();
        foreach (WearNTear piece in WearNTear.GetAllInstances().Where(PieceParts.IsPlain))
        {
            string kind = Utils.GetPrefabName(piece.gameObject);
            if (!counts.TryGetValue(kind, out (int Pieces, long[] Points) known))
            {
                known = (0, Distances.Select(far => Points(piece, far, tangent)).ToArray());
            }

            counts[kind] = (known.Pieces + 1, known.Points);
        }

        foreach (KeyValuePair<string, (int Pieces, long[] Points)> kind in counts
                     .OrderByDescending(one => one.Value.Pieces * one.Value.Points[1]).Take(Shown))
        {
            ModLog.Info($"ModelPoints: {kind.Key} x{kind.Value.Pieces}: {string.Join(" ", kind.Value.Points)}");
        }

        string all = string.Join(", ", Distances.Select((far, i) =>
            $"{far:0} m: {counts.Values.Sum(one => one.Pieces * one.Points[i]) / 1000000d:0.0}"));
        ModLog.Info($"ModelPoints all: {counts.Values.Sum(one => one.Pieces)} piece(s), millions of points from {all}");
        return $"points {all}, lod bias {QualitySettings.lodBias}";
    }

    /// What is in the points of each model of a piece? The log has the list. Returns how many models there are.
    [TestHook("KyPerformanceAndNetworking.modelData")]
    private static string ModelData(string prefab)
    {
        List<MeshFilter> models = ZNetScene.instance.GetPrefab(prefab).GetComponentsInChildren<MeshFilter>(true)
            .Where(one => one.sharedMesh != null).ToList();
        foreach (Mesh mesh in models.Select(one => one.sharedMesh).Distinct())
        {
            string layout = string.Join(" ", mesh.GetVertexAttributes()
                .Select(one => $"{one.attribute}:{one.format}x{one.dimension}@{one.stream}"));
            ModLog.Info($"ModelData: {prefab} {mesh.name}, {mesh.vertexCount} point(s), {layout}");
            for (int i = 0; i < mesh.subMeshCount; i++)
            {
                PointSource points = ModelPoints.Of(mesh, i);
                ModLog.Info($"ModelData: {mesh.name} {i}: " + (points == null
                    ? "cannot be joined"
                    : $"{points.Places.Length} point(s), normals " +
                      $"{Span(points.Normals.Select(one => one.magnitude))}, sides " +
                      $"{Span(points.Sides.Select(one => ((Vector3)one).magnitude))}, mirror " +
                      $"{Span(points.Sides.Select(one => one.w))}, normal to side {Span(points.Sides.Select((one, k) =>
                          Vector3.Dot(points.Normals[k].normalized, ((Vector3)one).normalized)))}, colours " +
                      $"{points.Colors.Distinct().Count()}, second texture {points.Others.Length}, texture " +
                      $"{Span(points.Looks.Select(one => one.x))} / {Span(points.Looks.Select(one => one.y))}"));
            }
        }

        return $"{models.Count} model(s)";
    }

    private static string Span(IEnumerable<float> numbers)
    {
        List<float> all = numbers.ToList();
        return all.Count == 0
            ? "none"
            : $"{all.Min():0.#####}..{all.Max():0.#####} ({all.Count(one => float.IsNaN(one))} broken)";
    }

    private static long Points(WearNTear piece, float distance, float tangent)
    {
        var drawn = new HashSet<Renderer>(piece.GetComponentsInChildren<MeshRenderer>(false));
        foreach (LODGroup group in piece.GetComponentsInChildren<LODGroup>(false))
        {
            LOD[] steps = group.GetLODs();
            int step = CellRules.DetailStep(group.size * group.transform.lossyScale.y, distance, tangent,
                QualitySettings.lodBias, steps.Select(one => one.screenRelativeTransitionHeight).ToArray());
            drawn.RemoveWhere(one => !steps[step].renderers.Contains(one) &&
                                     steps.Any(other => other.renderers.Contains(one)));
        }

        return drawn.Select(one => one.GetComponent<MeshFilter>()).Where(one => one != null && one.sharedMesh != null)
            .Sum(one => (long)one.sharedMesh.vertexCount);
    }
}
