// StormPictureTests.cs - unit tests: no storm in a house, and all of it outside (REN-28).

using System;
using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>The house is 10 m wide around the middle and 4 m high; the camera looks along z.</summary>
public class StormPictureTests
{
    private static readonly (float, float, float) Ahead = (0f, 0f, 1f);
    private static readonly (float, float, float) Right = (1f, 0f, 0f);

    [TestCase(0f, 2f, 0f, 1f, true, Description = "a flake in the room")]
    [TestCase(0f, 6f, 0f, 1f, false, Description = "a flake above the roof")]
    [TestCase(8f, 2f, 0f, 1f, false, Description = "a flake beside the house")]
    [TestCase(8f, 2f, 0f, 30f, true, Description = "a cloud beside the house that reaches into the room")]
    [TestCase(0f, 9f, 2f, 30f, true, Description = "a cloud above the roof that hangs into the room")]
    [TestCase(0f, 2f, 12f, 30f, false, Description = "a cloud before the door: seen through it")]
    [TestCase(0f, 2f, -9f, 30f, false, Description = "a cloud behind the camera")]
    public void FromInside(float x, float y, float z, float size, bool expected)
    {
        var view = new StormView((0f, 2f, -4f), Ahead, Right, true);
        Assert.That(StormPicture.IsInHouse((x, y, z), size, view, Indoors), Is.EqualTo(expected));
    }

    [TestCase(8f, 2f, 0f, 30f, false, Description = "a cloud beside the house")]
    [TestCase(0f, 2f, 0f, 30f, true, Description = "a cloud with its middle in the room")]
    public void FromOutside_OnlyWhatIsInTheRoom(float x, float y, float z, float size, bool expected)
    {
        var view = new StormView((0f, 2f, -30f), Ahead, Right, false);
        Assert.That(StormPicture.IsInHouse((x, y, z), size, view, Indoors), Is.EqualTo(expected));
    }

    private static bool Indoors(float x, float y, float z)
    {
        return Math.Abs(x) < 5f && Math.Abs(z) < 5f && y < 4f;
    }
}
