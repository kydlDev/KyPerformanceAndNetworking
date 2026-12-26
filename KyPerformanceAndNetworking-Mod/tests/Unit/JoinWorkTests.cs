// JoinWorkTests.cs - Joined models have the same points as the single ones (REN-02).

using System;
using System.Collections.Generic;
using System.Threading;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>REN-02: joined models have the same points as the single ones.</summary>
[TestFixture]
public class JoinWorkTests
{
    // a quarter turn around the upright axis, twice as high, and moved
    private static readonly Matrix4x4 Turned = new(new Vector4(0f, 0f, -1f, 0f), new Vector4(0f, 2f, 0f, 0f),
        new Vector4(1f, 0f, 0f, 0f), new Vector4(10f, 20f, 30f, 1f));

    private static PointSource Triangle()
    {
        return new PointSource
        {
            Places = new[] { new Vector3(1f, 2f, 3f), new Vector3(4f, 5f, 6f), new Vector3(1f, 2f, 3f) },
            Normals = new[] { Vector3.right, new Vector3(0f, 0.6f, 0.8f), Vector3.right },
            Sides = new[] { new Vector4(0f, 0f, 1f, -1f), new Vector4(1f, 0f, 0f, 1f), new Vector4(0f, 0f, 1f, 1f) },
            Looks = new[] { new Vector2(0.25f, 0.5f), new Vector2(1f, 0f), new Vector2(0f, 1f) },
            Corners = new[] { 0, 1, 2 }
        };
    }

    private static JoinWork Joined(JoinGroup group)
    {
        var work = new JoinWork(new List<JoinGroup> { group });
        work.Begin();
        Assert.That(SpinWait.SpinUntil(() => work.IsReady, 5000), Is.True, "the other thread is done");
        Assert.That(work.HasFailed, Is.False);
        return work;
    }

    private static float Number(uint word)
    {
        return BitConverter.ToSingle(BitConverter.GetBytes(word), 0);
    }

    [Test]
    public void SecondPart_IsTurnedMovedAndShifted()
    {
        var group = new JoinGroup();
        group.Add(Triangle(), Matrix4x4.identity, Vector2.zero);
        group.Add(Triangle(), Turned, new Vector2(-1.5f, 0.75f));
        JoinWork work = Joined(group);

        // place 3, normal 2, side 1, texture 2
        Assert.That(group.Words, Is.EqualTo(8));
        int at = 3 * group.Words;
        Assert.That(Number(work.Words[at]), Is.EqualTo(13f), "x");
        Assert.That(Number(work.Words[at + 1]), Is.EqualTo(24f), "y");
        Assert.That(Number(work.Words[at + 2]), Is.EqualTo(29f), "z");
        Assert.That((short)(work.Words[at + 4] & 0xFFFF), Is.EqualTo(-32767), "right becomes back");
        Assert.That((sbyte)(work.Words[at + 5] & 0xFF), Is.EqualTo(127), "forward becomes right");
        Assert.That((sbyte)(work.Words[at + 5] >> 24), Is.EqualTo(-127), "the mirrored side stays mirrored");
        Assert.That(Number(work.Words[at + 6]), Is.EqualTo(-1.25f), "texture x");
        Assert.That(Number(work.Words[at + 7]), Is.EqualTo(1.25f), "texture y");
    }

    [Test]
    public void StretchedModel_HasStraightNormals()
    {
        var group = new JoinGroup();
        group.Add(Triangle(), Turned, Vector2.zero);
        JoinWork work = Joined(group);
        int at = group.Words + 3;
        float x = (short)(work.Words[at] & 0xFFFF) / 32767f;
        float y = (short)(work.Words[at] >> 16) / 32767f;

        // the surface is twice as high, so it looks up half as much
        float length = (float)Math.Sqrt(0.3f * 0.3f + 0.8f * 0.8f);
        Assert.That(x, Is.EqualTo(0.8f / length).Within(0.0001f));
        Assert.That(y, Is.EqualTo(0.3f / length).Within(0.0001f));
    }

    [Test]
    public void Bounds_HoldEveryPoint()
    {
        var group = new JoinGroup();
        group.Add(Triangle(), Matrix4x4.identity, Vector2.zero);
        group.Add(Triangle(), Turned, Vector2.zero);
        Joined(group);
        Assert.That(group.Bounds.min, Is.EqualTo(new Vector3(1f, 2f, 3f)));
        Assert.That(group.Bounds.max, Is.EqualTo(new Vector3(16f, 30f, 29f)));
    }

    [Test]
    public void Shadow_NeedsFewerPoints()
    {
        PointSource shape = PointSource.ShapeOf(Triangle());
        Assert.That(shape.Places, Has.Length.EqualTo(2));
        Assert.That(shape.Corners, Is.EqualTo(new[] { 0, 1, 0 }));
        Assert.That(shape.Looks, Is.Empty);
    }
}
