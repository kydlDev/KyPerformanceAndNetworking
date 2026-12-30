// SolidShape.cs - The ground a kind of plant or rock takes up for the game's "is something there?" ray (REN-18).

using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.FarView.Infrastructure;

/// <summary>
///     The solid parts of a kind, seen from above, as circles around the point where it is put (REN-18). Read from the
///     colliders of the model, on the layers the game asks.
/// </summary>
internal static class SolidShape
{
    private static readonly Dictionary<GameObject, (Vector3 Middle, float Radius)[]> Known = new();

    internal static (Vector3 Middle, float Radius)[] Of(GameObject model)
    {
        if (!Known.TryGetValue(model, out (Vector3 Middle, float Radius)[] circles))
        {
            Known[model] = circles = Look(model);
        }

        return RuleLog.Decision("SolidShape.Of", circles);
    }

    private static (Vector3 Middle, float Radius)[] Look(GameObject model)
    {
        int layers = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece");
        Matrix4x4 toRoot = model.transform.worldToLocalMatrix;
        (Vector3 Middle, float Radius)[] circles = model.GetComponentsInChildren<Collider>(false)
            .Where(one => one.enabled && !one.isTrigger && (layers & (1 << one.gameObject.layer)) != 0)
            .Select(one => Circle(one, toRoot * one.transform.localToWorldMatrix))
            .Where(one => one.Radius > 0f).ToArray();
        RuleLog.Verbose($"SolidShape.Look: {model.name}, {circles.Length} circle(s)");
        return circles;
    }

    private static (Vector3 Middle, float Radius) Circle(Collider one, Matrix4x4 at)
    {
        (Vector3 middle, Vector3 half) = Box(one);
        Vector3 east = at.MultiplyVector(new Vector3(half.x, 0f, 0f));
        Vector3 up = at.MultiplyVector(new Vector3(0f, half.y, 0f));
        Vector3 north = at.MultiplyVector(new Vector3(0f, 0f, half.z));
        float wide = Mathf.Abs(east.x) + Mathf.Abs(up.x) + Mathf.Abs(north.x);
        float deep = Mathf.Abs(east.z) + Mathf.Abs(up.z) + Mathf.Abs(north.z);
        return RuleLog.Decision("SolidShape.Circle", (at.MultiplyPoint3x4(middle), (wide + deep) / 2f));
    }

    private static (Vector3 Middle, Vector3 Half) Box(Collider one)
    {
        (Vector3 Middle, Vector3 Half) box = one switch
        {
            BoxCollider cube => (cube.center, cube.size / 2f),
            SphereCollider ball => (ball.center, Vector3.one * ball.radius),
            CapsuleCollider pill => (pill.center, Pill(pill)),
            MeshCollider mesh when mesh.sharedMesh != null => (mesh.sharedMesh.bounds.center,
                mesh.sharedMesh.bounds.extents),
            _ => (Vector3.zero, Vector3.zero)
        };
        return RuleLog.Decision("SolidShape.Box", box);
    }

    private static Vector3 Pill(CapsuleCollider pill)
    {
        Vector3 half = Vector3.one * pill.radius;
        half[pill.direction] = Mathf.Max(pill.radius, pill.height / 2f);
        return RuleLog.Decision("SolidShape.Pill", half);
    }
}
