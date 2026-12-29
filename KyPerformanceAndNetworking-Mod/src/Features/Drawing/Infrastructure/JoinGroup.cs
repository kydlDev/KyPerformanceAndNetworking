// JoinGroup.cs - One material of a block of buildings: what is joined, and where the result lies (REN-02).

using System.Collections.Concurrent;
using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     One material of a block of buildings: what is joined, and where the result lies in the lists (REN-02). A point
///     takes only what its material needs: the direction of a surface in 16 bits for each axis, the direction of its
///     texture in 8 bits, no colours when all are white.
/// </summary>
internal sealed class JoinGroup
{
    private const int SmallNumbers = 65535;
    private const int BytesPerWord = 4;
    private const int LargeCorner = 4;
    private const int SmallCorner = 2;
    private const int PlaceWords = 3;
    private const int NormalWords = 2;
    private const int LookWords = 2;
    private const int MostSpare = 64;

    // the lists of blocks that are done
    private static readonly ConcurrentStack<List<(PointSource Source, Matrix4x4 At, Vector2 Shift)>> Spare = new();

    internal Material Material { get; set; }

    internal int Layer { get; set; }

    internal ShadowCastingMode Shadows { get; set; }

    internal bool Receives { get; set; }

    /// <summary>Only for the shadow, of all solid materials.</summary>
    internal bool IsShadow { get; set; }

    internal List<(PointSource Source, Matrix4x4 At, Vector2 Shift)> Parts { get; } =
        Spare.TryPop(out List<(PointSource Source, Matrix4x4 At, Vector2 Shift)> spare)
            ? spare
            : new List<(PointSource Source, Matrix4x4 At, Vector2 Shift)>();

    internal bool HasNormals { get; private set; }

    internal bool HasSides { get; private set; }

    internal bool HasColors { get; private set; }

    internal bool HasLooks { get; private set; }

    internal bool HasOthers { get; private set; }

    internal int Points { get; private set; }

    internal int Corners { get; private set; }

    /// <summary>Too many points for numbers of 16 bits?</summary>
    internal bool IsLarge => Points > SmallNumbers;

    /// <summary>How many numbers of 32 bits a point takes.</summary>
    internal int Words => PlaceWords + (HasNormals ? NormalWords : 0) + (HasSides ? 1 : 0) + (HasColors ? 1 : 0) +
                          TextureWords;

    private int TextureWords => (HasLooks ? LookWords : 0) + (HasOthers ? LookWords : 0);

    internal long Bytes => (long)Points * Words * BytesPerWord + (long)Corners * (IsLarge ? LargeCorner : SmallCorner);

    internal int FirstWord { get; set; }

    internal int FirstCorner { get; set; }

    internal Bounds Bounds { get; set; }

    internal void Add(PointSource source, Matrix4x4 at, Vector2 shift)
    {
        Parts.Add((source, at, shift));
        Points += source.Places.Length;
        Corners += source.Corners.Length;
        HasNormals |= source.Normals.Length > 0;
        HasSides |= source.Sides.Length > 0;
        HasColors |= source.Colors.Length > 0;
        HasLooks |= source.Looks.Length > 0;
        HasOthers |= source.Others.Length > 0;
        if (RuleLog.Due("JoinGroup.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("JoinGroup.Add", RuleLog.DetailSeconds, $"JoinGroup.Add: {Parts.Count} part(s), {Points} " +
                                                                  $"point(s) of {Words} words, shift {shift}");
        }
    }

    /// <summary>The block is done, and its list is free for another one; called from any thread.</summary>
    internal void Free()
    {
        int before = Parts.Count;
        Parts.Clear();
        if (Spare.Count < MostSpare)
        {
            Spare.Push(Parts);
        }

        if (RuleLog.Take("JoinGroup.Free", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"JoinGroup.Free: {before} part(s), {Spare.Count} spare list(s)");
        }
    }

    /// <summary>What a point consists of, for the graphics card.</summary>
    internal VertexAttributeDescriptor[] Layout()
    {
        var layout = new List<VertexAttributeDescriptor> { new(VertexAttribute.Position) };
        if (HasNormals)
        {
            layout.Add(new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm16, 4));
        }

        if (HasSides)
        {
            layout.Add(new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4));
        }

        if (HasColors)
        {
            layout.Add(new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4));
        }

        if (HasLooks)
        {
            layout.Add(new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2));
        }

        if (HasOthers)
        {
            layout.Add(new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 2));
        }

        RuleLog.Verbose($"JoinGroup.Layout: {layout.Count} thing(s) in {Words} words");
        return layout.ToArray();
    }
}
