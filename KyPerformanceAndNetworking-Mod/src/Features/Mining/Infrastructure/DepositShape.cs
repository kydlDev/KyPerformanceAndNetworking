// DepositShape.cs - The joined shape of one kind of undamaged deposit, and what it was joined from (REN-03).

using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KyPerformanceAndNetworking.Features.Mining.Infrastructure;

/// <summary>The joined shape of one kind of undamaged deposit, and what it was joined from (REN-03).</summary>
internal sealed class DepositShape
{
    // places of the same model in the same kind of deposit are equal to the last digit
    private const float Tolerance = 0.0001f;
    private const int Numbers = 16;
    private static readonly Type Kind = AccessTools.Inner(typeof(MineRock5), "HitArea");
    private static readonly FieldInfo Health = AccessTools.Field(Kind, "m_health");
    private static readonly FieldInfo Solid = AccessTools.Field(Kind, "m_collider");
    private static readonly FieldInfo Drawn = AccessTools.Field(Kind, "m_meshRenderer");
    private static readonly FieldInfo Model = AccessTools.Field(Kind, "m_meshFilter");
    private readonly Material[] _materials;
    private readonly (Mesh Mesh, Material Material, Matrix4x4 At)[] _parts;

    /// <param name="deposit">An undamaged deposit whose shape the game has just joined.</param>
    /// <param name="parts">The game's list of its parts.</param>
    /// <param name="built">Its own shape. A copy is kept, so nothing that happens to that deposit changes it.</param>
    /// <param name="materials">What the joined shape is drawn with.</param>
    internal DepositShape(MineRock5 deposit, IList parts, Mesh built, Material[] materials)
    {
        _parts = parts.Cast<object>().Select(part => Describe(deposit, part)).ToArray();
        _materials = materials;
        Shared = Object.Instantiate(built);
        Shared.name = $"KyPAN {deposit.name}";
        ModLog.Verbose($"DepositShape: {deposit.name}, {_parts.Length} part(s), {Shared.vertexCount} point(s)");
    }

    /// <summary>The one shape for all of them. Never changed.</summary>
    internal Mesh Shared { get; }

    /// <summary>Is no part broken?</summary>
    internal static bool IsWhole(IList parts)
    {
        bool result = parts.Cast<object>().All(part => (float)Health.GetValue(part) > 0f);
        return RuleLog.Decision("DepositShape.IsWhole", result);
    }

    /// <summary>Expected outcome: true when the game would join exactly the same shape.</summary>
    internal bool Fits(MineRock5 deposit, IList parts, Material[] materials)
    {
        bool fits = parts.Count == _parts.Length && materials.SequenceEqual(_materials);
        for (int i = 0; i < parts.Count && fits; i++)
        {
            (Mesh mesh, Material material, Matrix4x4 at) = Describe(deposit, parts[i]);
            fits = mesh == _parts[i].Mesh && material == _parts[i].Material && IsNear(at, _parts[i].At);
        }

        ModLog.Verbose($"DepositShape.Fits: {deposit.name}, returns {fits}");
        return fits;
    }

    /// <summary>What the game does to the parts of an undamaged deposit after it joined them.</summary>
    internal static void HideParts(IList parts)
    {
        foreach (object part in parts)
        {
            ((MeshRenderer)Drawn.GetValue(part)).enabled = false;
            ((Collider)Solid.GetValue(part)).gameObject.SetActive(true);
        }

        ModLog.Verbose($"DepositShape.HideParts: {parts.Count} part(s)");
    }

    private static (Mesh Mesh, Material Material, Matrix4x4 At) Describe(MineRock5 deposit, object part)
    {
        var model = (MeshFilter)Model.GetValue(part);

        // step by step from the part to the deposit: exact also ten kilometres away from the middle of the world
        Matrix4x4 at = Matrix4x4.identity;
        for (Transform one = model.transform; one != deposit.transform; one = one.parent)
        {
            at = Matrix4x4.TRS(one.localPosition, one.localRotation, one.localScale) * at;
        }

        ModLog.Verbose($"DepositShape.Describe: {model.name}, returns its place in {deposit.name}");
        return (model.sharedMesh, ((MeshRenderer)Drawn.GetValue(part)).sharedMaterial, at);
    }

    private static bool IsNear(Matrix4x4 one, Matrix4x4 other)
    {
        bool result = Enumerable.Range(0, Numbers).All(i => Mathf.Abs(one[i] - other[i]) < Tolerance);
        return RuleLog.Decision("DepositShape.IsNear", result);
    }
}
