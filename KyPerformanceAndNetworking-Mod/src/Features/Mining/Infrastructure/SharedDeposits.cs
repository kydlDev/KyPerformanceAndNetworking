// SharedDeposits.cs - Undamaged deposits of one kind share one shape (REN-03).

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Memory.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Mining.Infrastructure;

/// <summary>
///     Undamaged deposits of one kind share one shape (REN-03). The game joins up to a hundred parts for every deposit
///     that appears, and the result is the same each time. Before the first part breaks, a deposit gets a shape of its
///     own again.
/// </summary>
internal static class SharedDeposits
{
    private static readonly Dictionary<string, DepositShape> Shapes = new();
    private static readonly HashSet<Mesh> Shared = new();
    private static readonly List<(GameObject Deposit, MeshFilter Filter)> Users = new();

    internal static bool IsShared(Mesh mesh)
    {
        return RuleLog.Decision("SharedDeposits.IsShared", mesh != null && Shared.Contains(mesh));
    }

    /// <summary>The shape for this deposit; null when the game must join it.</summary>
    internal static Mesh Find(MineRock5 deposit, IList parts, MeshRenderer drawn)
    {
        bool known = Shapes.TryGetValue(KindOf(deposit), out DepositShape shape);
        bool fits = known && DepositShape.IsWhole(parts) && shape.Fits(deposit, parts, drawn.sharedMaterials);
        MiningFeature.SameShapes.Counter.Count(!fits);
        ModLog.Verbose($"SharedDeposits.Find: {deposit.name}, known={known}, returns one={fits}");
        return fits ? shape.Shared : null;
    }

    /// <summary>
    ///     Everything the game's method does for an undamaged deposit, without joining anything. Its own empty shape is
    ///     thrown away.
    /// </summary>
    internal static void Use(MineRock5 deposit, Mesh shape, IList parts, MeshFilter filter, MeshRenderer drawn,
        List<Renderer> others)
    {
        Mesh own = filter.sharedMesh;
        filter.sharedMesh = shape;
        if (own != null && own != shape)
        {
            Object.Destroy(own);
            Users.Add((deposit.gameObject, filter));
        }

        DepositShape.HideParts(parts);
        drawn.enabled = true;
        LODGroup details = deposit.GetComponent<LODGroup>();
        LOD[] steps = details.GetLODs();
        steps[0].renderers = others.Append(drawn).ToArray();
        details.SetLODs(steps);
        ModLog.Verbose($"SharedDeposits.Use: {deposit.name}, {Users.Count} deposit(s) share a shape");
    }

    /// <summary>The game is going to join this deposit: it must never write into the shared shape.</summary>
    internal static void GiveOwn(GameObject deposit, MeshFilter filter)
    {
        bool shared = IsShared(filter.sharedMesh);
        if (shared)
        {
            var own = new Mesh();
            filter.mesh = own;
            CopyKeeper.Keep(deposit, own);
        }

        ModLog.Verbose($"SharedDeposits.GiveOwn: {deposit.name}, had a shared one={shared}");
    }

    /// <summary>The game has joined a deposit. The first undamaged one of its kind is the pattern.</summary>
    internal static void Remember(MineRock5 deposit, IList parts, MeshFilter filter, MeshRenderer drawn)
    {
        string kind = KindOf(deposit);
        bool news = !Shapes.ContainsKey(kind) && DepositShape.IsWhole(parts) && filter.sharedMesh != null &&
                    filter.sharedMesh.vertexCount > 0;
        if (news)
        {
            Shapes[kind] = new DepositShape(deposit, parts, filter.sharedMesh, drawn.sharedMaterials);
            Shared.Add(Shapes[kind].Shared);
        }

        ModLog.Verbose($"SharedDeposits.Remember: {kind}, new={news}, {Shapes.Count} kind(s)");
    }

    /// <summary>The feature is switched off or the world ends: every deposit gets its own shape again.</summary>
    internal static void Forget()
    {
        ModLog.Verbose($"SharedDeposits.Forget: {Shapes.Count} kind(s), {Users.Count} deposit(s)");
        foreach ((GameObject deposit, MeshFilter filter) in Users.Where(one =>
                     one.Deposit != null && IsShared(one.Filter.sharedMesh)))
        {
            Mesh own = Object.Instantiate(filter.sharedMesh);
            filter.mesh = own;
            CopyKeeper.Keep(deposit, own);
        }

        foreach (Mesh shape in Shared)
        {
            Object.Destroy(shape);
        }

        Users.Clear();
        Shared.Clear();
        Shapes.Clear();
    }

    private static string KindOf(MineRock5 deposit)
    {
        return RuleLog.Decision("SharedDeposits.KindOf", Utils.GetPrefabName(deposit.gameObject));
    }
}
