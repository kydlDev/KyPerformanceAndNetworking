// ReadableMeshes.cs - Models that only the graphics card has are read back once (REN-02).

using System.Collections.Generic;
using KydlCore.Common;
using UnityEngine;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Models that only the graphics card has are read back once (REN-02), because the engine can only join models it
///     can read. The copy is kept as long as the world is open.
/// </summary>
internal static class ReadableMeshes
{
    private static readonly Dictionary<Mesh, Mesh> Copies = new();

    /// <summary>Expected outcome: a model that can be read; null when that is not possible.</summary>
    internal static Mesh Of(Mesh mesh)
    {
        Mesh result = mesh.isReadable ? mesh : null;
        if (result == null && !Copies.TryGetValue(mesh, out result))
        {
            result = SystemInfo.supportsComputeShaders ? Copy(mesh) : null;
            Copies[mesh] = result;
        }

        ModLog.Verbose($"ReadableMeshes.Of: {mesh.name}, readable={mesh.isReadable}, returns {result != null}");
        return result;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"ReadableMeshes.Forget: {Copies.Count} copy(ies)");
        foreach (Mesh copy in Copies.Values)
        {
            Object.Destroy(copy);
        }

        Copies.Clear();
    }

    // the bytes go over as they are, so points, colours and light stay the same
    private static Mesh Copy(Mesh mesh)
    {
        var copy = new Mesh { name = mesh.name, indexFormat = mesh.indexFormat };
        copy.SetVertexBufferParams(mesh.vertexCount, mesh.GetVertexAttributes());
        for (int stream = 0; stream < mesh.vertexBufferCount; stream++)
        {
            using GraphicsBuffer points = mesh.GetVertexBuffer(stream);
            byte[] bytes = new byte[points.count * points.stride];
            points.GetData(bytes);
            copy.SetVertexBufferData(bytes, 0, 0, bytes.Length, stream);
        }

        using GraphicsBuffer corners = mesh.GetIndexBuffer();
        byte[] numbers = new byte[corners.count * corners.stride];
        corners.GetData(numbers);
        copy.SetIndexBufferParams(corners.count, mesh.indexFormat);
        copy.SetIndexBufferData(numbers, 0, 0, numbers.Length);
        copy.subMeshCount = mesh.subMeshCount;
        for (int part = 0; part < mesh.subMeshCount; part++)
        {
            copy.SetSubMesh(part, mesh.GetSubMesh(part), MeshUpdateFlags.DontRecalculateBounds);
        }

        copy.bounds = mesh.bounds;
        ModLog.Verbose($"ReadableMeshes.Copy: {mesh.name}, {mesh.vertexCount} point(s), {corners.count} corner(s)");
        return copy;
    }
}
