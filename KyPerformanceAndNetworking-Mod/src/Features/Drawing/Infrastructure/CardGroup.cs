// CardGroup.cs - All copies of one model in a base, in buffers of the graphics card (REN-22, second way).

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>All copies of one model in a base, in buffers of the graphics card (REN-22, second way).</summary>
internal sealed class CardGroup : IDisposable
{
    private const int PlaceBytes = 64;
    private const int NumberBytes = 4;
    private const int PerRun = 64;
    private const int OrderNumbers = 5;
    private static readonly int Places = Shader.PropertyToID("_Places");
    private static readonly int Seen = Shader.PropertyToID("_Seen");
    private static readonly int SideList = Shader.PropertyToID("_Sides");
    private static readonly int Ball = Shader.PropertyToID("_Ball");
    private static readonly int Amount = Shader.PropertyToID("_Count");
    private readonly int _layer;
    private readonly Material _look;
    private readonly Mesh _mesh;
    private readonly ComputeBuffer _order;
    private readonly int _subMesh;
    private Bounds _box;
    private HashSet<CopyGroup> _from = new();
    private ComputeBuffer _places;
    private ComputeBuffer _seen;

    internal CardGroup(Mesh mesh, int subMesh, Material material, int layer, Shader shader)
    {
        (_mesh, _subMesh, _layer) = (mesh, subMesh, layer);
        _look = new Material(material) { shader = shader, name = "KyPAN copies" };
        _order = new ComputeBuffer(1, OrderNumbers * NumberBytes, ComputeBufferType.IndirectArguments);
        _order.SetData(new[]
        {
            mesh.GetIndexCount(subMesh), 0u, mesh.GetIndexStart(subMesh), mesh.GetBaseVertex(subMesh), 0u
        });
        RuleLog.Verbose($"CardGroup: {mesh.name}, {material.name}");
    }

    internal int Count { get; private set; }

    public void Dispose()
    {
        RuleLog.Decision("CardGroup.Dispose", Count);
        _places?.Dispose();
        _seen?.Dispose();
        _order.Dispose();
        Object.Destroy(_look);
    }

    /// <summary>These blocks have copies of it now.</summary>
    internal void Set(List<CopyGroup> groups)
    {
        bool same = _from.SetEquals(groups);
        if (!same)
        {
            _from = new HashSet<CopyGroup>(groups);
            Matrix4x4[] all = groups.SelectMany(one => one.Places).ToArray();
            Release();
            Count = all.Length;
            _places = new ComputeBuffer(Count, PlaceBytes);
            _places.SetData(all);
            _seen = new ComputeBuffer(Count, NumberBytes, ComputeBufferType.Append);
            _look.SetBuffer(Places, _places);
            _look.SetBuffer(Seen, _seen);
            _box = groups[0].Box;
            groups.ForEach(one => _box.Encapsulate(one.Box));
        }

        RuleLog.Decision("CardGroup.Set", same);
    }

    internal void Draw(ComputeShader chooser, Vector4[] sides)
    {
        _seen.SetCounterValue(0);
        Vector3 middle = _mesh.bounds.center;
        chooser.SetBuffer(0, Places, _places);
        chooser.SetBuffer(0, Seen, _seen);
        chooser.SetVectorArray(SideList, sides);
        chooser.SetVector(Ball, new Vector4(middle.x, middle.y, middle.z, _mesh.bounds.extents.magnitude));
        chooser.SetInt(Amount, Count);
        chooser.Dispatch(0, (Count + PerRun - 1) / PerRun, 1, 1);
        ComputeBuffer.CopyCount(_seen, _order, NumberBytes);

        // the shadows of solid pieces come from the joined shadow model of each block
        Graphics.DrawMeshInstancedIndirect(_mesh, _subMesh, _look, _box, _order, 0, null, ShadowCastingMode.Off, true,
            _layer);
        RuleLog.Decision("CardGroup.Draw", Count);
    }

    private void Release()
    {
        RuleLog.Decision("CardGroup.Release", Count);
        _places?.Release();
        _seen?.Release();
        (_places, _seen) = (null, null);
    }
}
