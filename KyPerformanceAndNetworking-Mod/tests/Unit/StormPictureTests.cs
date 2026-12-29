// StormPictureTests.cs - unit tests: no storm in a house, and all of it outside (REN-28).

using System;
using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>The house is 10 m wide around the middle and 4 m high; the camera looks along z.</summary>
public class StormPictureTests
{
    private static readonly (float, float, float) Ahead = (0f, 0f, 1f);
    private static readonly (float, float, float) Right = (1f, 0f, 0f);
    private static readonly (float, float, float) Up = (0f, 1f, 0f);

    // a screen of 21:9 with the usual width of view
    private static readonly (float, float) Wide = (1.5f, 0.64f);

    [TestCase(0f, 2f, 0f, 1f, true, Description = "a flake in the room")]
    [TestCase(0f, 6f, 0f, 1f, false, Description = "a flake above the roof")]
    [TestCase(8f, 2f, 0f, 1f, false, Description = "a flake beside the house")]
    [TestCase(8f, 2f, 0f, 30f, true, Description = "a cloud beside the house that reaches into the room")]
    [TestCase(0f, 9f, 2f, 30f, true, Description = "a cloud above the roof that hangs into the room")]
    [TestCase(0f, 2f, 12f, 30f, false, Description = "a cloud before the door: seen through it")]
    [TestCase(9.5f, 2f, 0f, 10f, true, Description = "a cloud that shows only at the right edge of a wide screen")]
    [TestCase(-9.5f, 2f, 0f, 10f, true, Description = "a cloud that shows only at the left edge of a wide screen")]
    [TestCase(0f, 2f, -9f, 30f, false, Description = "a cloud behind the camera")]
    public void FromInside(float x, float y, float z, float size, bool expected)
    {
        Assert.That(IsInHouse((x, y, z), size, -4f, true), Is.EqualTo(expected));
    }

    [TestCase(8f, 2f, 0f, 30f, false, Description = "a cloud beside the house")]
    [TestCase(0f, 2f, 0f, 30f, true, Description = "a cloud with its middle in the room")]
    public void FromOutside_OnlyWhatIsInTheRoom(float x, float y, float z, float size, bool expected)
    {
        Assert.That(IsInHouse((x, y, z), size, -30f, false), Is.EqualTo(expected));
    }

    // wherever a cloud is, nothing of it covers a place of the room that is on the screen
    [Test]
    public void NoCloudThatStays_ShowsInTheRoom()
    {
        var random = new Random(28);
        int stay = 0;
        (StormView view, RoomInView room) = Look(-4f, true);
        for (int i = 0; i < 20000; i++)
        {
            (float X, float Y, float Z) middle = (Any(random, 30f), Any(random, 15f), Any(random, 30f));
            float size = 1f + (float)random.NextDouble() * 31f;
            if (!StormPicture.IsInHouse(middle, size, view, room, Indoors) && middle.Z is > -4f and < 5f)
            {
                stay++;
                float half = size / 2f;
                float left = Math.Max(Math.Max(middle.X - half, -4.9f), -1.5f * (middle.Z + 4f));
                float right = Math.Min(Math.Min(middle.X + half, 4.9f), 1.5f * (middle.Z + 4f));
                float low = Math.Max(middle.Y - half, 2f - 0.64f * (middle.Z + 4f));
                float high = Math.Min(Math.Min(middle.Y + half, 3.9f), 2f + 0.64f * (middle.Z + 4f));
                Assert.That(right - left < 1.7f || high - low < 2.6f, Is.True, $"{middle}, {size:0.0} m wide");
            }
        }

        Assert.That(stay, Is.GreaterThan(100), "the test looks at nothing");
    }

    private static float Any(Random random, float most)
    {
        return (float)(random.NextDouble() * 2d - 1d) * most;
    }

    private static bool IsInHouse((float, float, float) middle, float size, float cameraZ, bool inHouse)
    {
        (StormView view, RoomInView room) = Look(cameraZ, inHouse);
        return StormPicture.IsInHouse(middle, size, view, room, Indoors);
    }

    private static (StormView View, RoomInView Room) Look(float cameraZ, bool inHouse)
    {
        var view = new StormView((0f, 2f, cameraZ), Ahead, Right, Up, Wide, inHouse);
        var room = new RoomInView();
        room.Look(view, Indoors);
        return (view, room);
    }

    private static bool Indoors(float x, float y, float z)
    {
        return Math.Abs(x) < 5f && Math.Abs(z) < 5f && y < 4f;
    }
}
