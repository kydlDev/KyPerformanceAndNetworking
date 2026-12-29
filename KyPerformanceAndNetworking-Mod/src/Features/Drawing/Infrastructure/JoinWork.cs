// JoinWork.cs - Another thread joins the models of a block of buildings (REN-02).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Execution;
using UnityEngine;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Another thread joins the models of a block of buildings (REN-02). The main thread says what is joined, goes on
///     with the game, and later only hands the finished lists to the graphics card.
/// </summary>
internal sealed class JoinWork
{
    private const int ByteBits = 8;
    private const float Most16 = 32767f;
    private const float Most8 = 127f;
    private const int Half = 16;
    private const int LastByte = 24;
    private const uint Low16 = 0xFFFF;
    private const uint Low8 = 0xFF;
    private const uint AllWhite = 0xFFFFFFFF;

    private const MeshUpdateFlags Quick = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds |
                                          MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;

    // the lists of blocks before. With only one, a small block could take the place of the large lists, and the next
    // large block made new ones: 2 to 5 MB of garbage in every second of a walk through a base (2026-12-27)
    private const int MostSpare = 3;
    private static readonly List<Lists> Spare = new();

    private readonly List<JoinGroup> _groups;
    private int _free;
    private volatile bool _givenUp;
    private Lists _lists;
    private volatile bool _ready;
    private (int Words, int Large, int Small) _sizes;

    internal JoinWork(List<JoinGroup> groups)
    {
        _groups = groups;
        RuleLog.Verbose($"JoinWork: {groups.Count} material(s)");
    }

    /// <summary>Did the other thread finish?</summary>
    internal bool IsReady => _ready;

    /// <summary>Something went wrong; there is no result.</summary>
    internal bool HasFailed { get; private set; }

    /// <summary>Where joined blocks are kept until the next time; null keeps none (REN-15).</summary>
    internal static IByteStore Store { get; set; }

    /// <summary>What joining and reading take on this PC.</summary>
    internal static WorkTimes Times { get; } = new();

    /// <summary>The numbers of all points, for tests.</summary>
    internal uint[] Words => _lists.Words;

    internal static void Forget()
    {
        lock (Spare)
        {
            RuleLog.Verbose($"JoinWork.Forget: kept lists={Spare.Count}");
            Spare.Clear();
        }
    }

    internal void Begin()
    {
        int words = 0;
        int large = 0;
        int small = 0;
        foreach (JoinGroup group in _groups)
        {
            group.FirstWord = words;
            group.FirstCorner = group.IsLarge ? large : small;
            words += group.Points * group.Words;
            large += group.IsLarge ? group.Corners : 0;
            small += group.IsLarge ? 0 : group.Corners;
        }

        _lists = Take();
        _lists.Fit(words, large, small);
        _sizes = (words, large, small);
        Workers.All.Run(Work);
        RuleLog.Verbose($"JoinWork.Begin: {words} word(s), {large} + {small} corner(s)");
    }

    /// <summary>The lists are free for the next block.</summary>
    internal void End()
    {
        RuleLog.Verbose($"JoinWork.End: ready={_ready}");
        if (_ready)
        {
            Free();
        }
    }

    /// <summary>
    ///     Nobody needs the result any more, because something changed in the block. The lists are free when the other
    ///     thread is done; thrown away they would be many megabytes of garbage.
    /// </summary>
    internal void GiveUp()
    {
        _givenUp = true;
        RuleLog.Verbose($"JoinWork.GiveUp: ready={_ready}");
        if (_ready)
        {
            Free();
        }
    }

    // from both threads, but only once
    private void Free()
    {
        bool first = Interlocked.Exchange(ref _free, 1) == 0;
        if (first)
        {
            _groups.ForEach(group => group.Free());
            Keep(_lists);
        }

        if (RuleLog.Take("JoinWork.Free", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"JoinWork.Free: first={first}");
        }
    }

    // the largest ones: they fit nearly every block
    private static Lists Take()
    {
        Lists largest;
        lock (Spare)
        {
            largest = Spare.OrderByDescending(one => one.Size).FirstOrDefault();
            Spare.Remove(largest);
        }

        return RuleLog.Decision("JoinWork.Take", largest ?? new Lists());
    }

    // from both threads; when there are too many, the smallest one goes
    private static void Keep(Lists lists)
    {
        lock (Spare)
        {
            Spare.Add(lists);
            if (Spare.Count > MostSpare)
            {
                Spare.Remove(Spare.OrderBy(one => one.Size).First());
            }
        }

        if (RuleLog.Take("JoinWork.Keep", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"JoinWork.Keep: room for {lists.Size} number(s)");
        }
    }

    /// <summary>On the main thread: the joined model of one material, on its way to the graphics card.</summary>
    internal Mesh MeshOf(JoinGroup group)
    {
        var mesh = new Mesh();
        mesh.SetVertexBufferParams(group.Points, group.Layout());
        mesh.SetVertexBufferData(_lists.Words, group.FirstWord, 0, group.Points * group.Words, 0, Quick);
        if (group.IsLarge)
        {
            mesh.SetIndexBufferParams(group.Corners, IndexFormat.UInt32);
            mesh.SetIndexBufferData(_lists.Large, group.FirstCorner, 0, group.Corners, Quick);
        }
        else
        {
            mesh.SetIndexBufferParams(group.Corners, IndexFormat.UInt16);
            mesh.SetIndexBufferData(_lists.Small, group.FirstCorner, 0, group.Corners, Quick);
        }

        mesh.subMeshCount = 1;
        var all = new SubMeshDescriptor(0, group.Corners);
        all.firstVertex = 0;
        all.vertexCount = group.Points;
        all.bounds = group.Bounds;
        mesh.SetSubMesh(0, all, Quick);
        mesh.bounds = group.Bounds;
        mesh.UploadMeshData(true);
        RuleLog.Verbose($"JoinWork.MeshOf: {group.Parts.Count} part(s), {group.Points} point(s), {group.Bounds}");
        return mesh;
    }

    private JoinNumbers Numbers()
    {
        return new JoinNumbers
        {
            Words = _lists.Words,
            WordCount = _sizes.Words,
            Large = _lists.Large,
            LargeCount = _sizes.Large,
            Small = _lists.Small,
            SmallCount = _sizes.Small
        };
    }

    // on another thread
    private void Work()
    {
        try
        {
            var clock = Stopwatch.StartNew();
            IByteStore store = Store;
            string name = store == null ? null : JoinFile.NameOf(_groups);
            bool read = store != null && JoinFile.TryLoad(store.Read(name), _groups, Numbers());
            if (!read)
            {
                _groups.ForEach(Join);
            }

            Times.Add(read, clock.Elapsed.TotalMilliseconds);
            if (store != null && !read)
            {
                store.Write(name, JoinFile.Save(_groups, Numbers()));
            }
        }
        catch (Exception ex)
        {
            HasFailed = true;
            ThreadNotes.Warn($"JoinWork.Work: {ex.GetType().FullName}: {ex.Message}. This block of buildings is " +
                             $"drawn piece by piece.");
        }

        _ready = true;
        if (_givenUp)
        {
            Free();
        }

        if (RuleLog.Take("JoinWork.Work", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"JoinWork.Work: {_groups.Count} material(s), failed={HasFailed}");
        }
    }

    private void Join(JoinGroup group)
    {
        int word = group.FirstWord;
        int corner = group.FirstCorner;
        int first = 0;
        Vector3 low = Vector3.positiveInfinity;
        Vector3 high = Vector3.negativeInfinity;
        foreach ((PointSource Source, Matrix4x4 At, Vector2 Shift) part in group.Parts)
        {
            PutPoints(group, part, word, ref low, ref high);
            int[] corners = part.Source.Corners;
            for (int i = 0; i < corners.Length; i++)
            {
                if (group.IsLarge)
                {
                    _lists.Large[corner + i] = (uint)(first + corners[i]);
                }
                else
                {
                    _lists.Small[corner + i] = (ushort)(first + corners[i]);
                }
            }

            corner += corners.Length;
            first += part.Source.Places.Length;
            word += part.Source.Places.Length * group.Words;
        }

        group.Bounds = new Bounds((low + high) * Units.Half, high - low);
        if (RuleLog.Take("JoinWork.Join", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"JoinWork.Join: {group.Parts.Count} part(s), {group.Points} point(s)");
        }
    }

    private void PutPoints(JoinGroup group, (PointSource Source, Matrix4x4 At, Vector2 Shift) part, int word,
        ref Vector3 low, ref Vector3 high)
    {
        uint[] words = _lists.Words;
        PointSource from = part.Source;
        Matrix4x4 at = part.At;
        var x = new Vector3(at.m00, at.m01, at.m02);
        var y = new Vector3(at.m10, at.m11, at.m12);
        var z = new Vector3(at.m20, at.m21, at.m22);
        var move = new Vector3(at.m03, at.m13, at.m23);

        // a surface of a stretched model looks another way than its points move
        var acrossX = Vector3.Cross(y, z);
        var acrossY = Vector3.Cross(z, x);
        var acrossZ = Vector3.Cross(x, y);
        for (int i = 0; i < from.Places.Length; i++)
        {
            Vector3 place = Turn(x, y, z, from.Places[i]) + move;
            low = Vector3.Min(low, place);
            high = Vector3.Max(high, place);
            words[word++] = Bits.Of(place.x);
            words[word++] = Bits.Of(place.y);
            words[word++] = Bits.Of(place.z);
            if (group.HasNormals)
            {
                Vector3 up = Turn(acrossX, acrossY, acrossZ, At(from.Normals, i, Vector3.up)).normalized;
                words[word++] = In16(up.x) | (In16(up.y) << Half);
                words[word++] = In16(up.z);
            }

            if (group.HasSides)
            {
                Vector4 side = At(from.Sides, i, new Vector4(1f, 0f, 0f, 1f));
                Vector3 turned = Turn(x, y, z, side).normalized;
                words[word++] = In8(turned.x) | (In8(turned.y) << ByteBits) | (In8(turned.z) << Half) |
                                (In8(side.w) << LastByte);
            }

            if (group.HasColors)
            {
                words[word++] = from.Colors.Length > 0 ? In32(from.Colors[i]) : AllWhite;
            }

            if (group.HasLooks)
            {
                Vector2 look = At(from.Looks, i, Vector2.zero) + part.Shift;
                words[word++] = Bits.Of(look.x);
                words[word++] = Bits.Of(look.y);
            }

            if (group.HasOthers)
            {
                Vector2 other = At(from.Others, i, Vector2.zero);
                words[word++] = Bits.Of(other.x);
                words[word++] = Bits.Of(other.y);
            }
        }

        if (RuleLog.Take("JoinWork.PutPoints", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"JoinWork.PutPoints: {from.Places.Length} point(s), shift {part.Shift}");
        }
    }

    private static T At<T>(T[] all, int i, T other)
    {
        return all.Length > 0 ? all[i] : other;
    }

    private static Vector3 Turn(Vector3 x, Vector3 y, Vector3 z, Vector3 one)
    {
        return new Vector3(Vector3.Dot(x, one), Vector3.Dot(y, one), Vector3.Dot(z, one));
    }

    private static uint In16(float share)
    {
        return (uint)Mathf.RoundToInt(Mathf.Clamp(share, -1f, 1f) * Most16) & Low16;
    }

    private static uint In8(float share)
    {
        return (uint)Mathf.RoundToInt(Mathf.Clamp(share, -1f, 1f) * Most8) & Low8;
    }

    private static uint In32(Color32 color)
    {
        return color.r | ((uint)color.g << ByteBits) | ((uint)color.b << Half) | ((uint)color.a << LastByte);
    }

    // the same 32 bits, once as a number with a comma and once without
    [StructLayout(LayoutKind.Explicit)]
    private record struct Bits
    {
        [FieldOffset(0)] private float _number;
        [FieldOffset(0)] private readonly uint _word;

        internal static uint Of(float number)
        {
            return new Bits { _number = number }._word;
        }
    }

    private sealed class Lists
    {
        internal uint[] Words { get; private set; } = Array.Empty<uint>();

        internal uint[] Large { get; private set; } = Array.Empty<uint>();

        internal ushort[] Small { get; private set; } = Array.Empty<ushort>();

        internal long Size => (long)Words.Length + Large.Length + Small.Length;

        // a quarter more, so the next larger block needs no new ones
        internal void Fit(int words, int large, int small)
        {
            Words = Words.Length < words ? new uint[words + words / Units.Quarter] : Words;
            Large = Large.Length < large ? new uint[large + large / Units.Quarter] : Large;
            Small = Small.Length < small ? new ushort[small + small / Units.Quarter] : Small;
            RuleLog.Verbose($"JoinWork.Lists: room for {Words.Length}, {Large.Length} and {Small.Length}");
        }
    }
}
