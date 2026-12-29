// StormEdgeTests.cs - unit tests: a storm seen from inside a house, with numbers to check by hand (REN-28).

using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>
///     The camera stands in the middle of the world and looks along z, its picture is as wide and high as the way is
///     long. Of all places it looks at, only the right upper corner is in the house: 9.75, 9.75, 9.75.
/// </summary>
public class StormEdgeTests
{
    private const float Corner = 9.75f;

    [Test]
    public void View_FromAnyPlace_InAnyDirection()
    {
        var view = new StormView((1f, 2f, 3f), (0.5f, -1f, 2f), (3f, 0.25f, -1.5f), (-2f, 4f, 0.5f), (1.5f, 0.75f),
            true);
        Assert.That(view.At(2f, 0.5f, 1f), Is.EqualTo((3.5f, 6.375f, 5.5f)));
        Assert.That(view.Away((4f, 6f, 8f)), Is.EqualTo(7.5f));
    }

    [TestCase(0f, 0f, 0f, true)]
    [TestCase(0f, 0f, 1.3f, true)]
    [TestCase(1.5f, 0f, 0f, false)]
    [TestCase(0f, 1.5f, 0f, false)]
    [TestCase(0f, 0f, 1.5f, false)]
    [TestCase(1f, 1f, 0f, false, Description = "exactly at the edge of the cloud")]
    public void Room_ACloudOfTwoMetres(float x, float y, float z, bool covered)
    {
        RoomInView room = Room();
        Assert.That(room.IsCoveredBy(Corner, (Corner + x, Corner + y, Corner + z), 2f), Is.EqualTo(covered));
    }

    [Test]
    public void Room_FromOutside_NothingIsLeftOfTheLastLook()
    {
        RoomInView room = Room();
        room.Look(View(false), IsCorner);
        Assert.That(room.IsCoveredBy(Corner, (Corner, Corner, Corner), 2f), Is.False);
    }

    [Test]
    public void Room_LooksNowhereOutsideThePicture()
    {
        var room = new RoomInView();
        room.Look(View(true), (_, y, z) => y > z * 1.5f);
        Assert.That(room.IsCoveredBy(Corner, (0f, 20f, Corner), 60f), Is.False);
    }

    [Test]
    public void Room_AtTheCameraAndAtTheEnd()
    {
        var room = new RoomInView();
        room.Look(View(true), (_, _, _) => true);
        Assert.That(room.IsCoveredBy(0f, (0f, 0f, 0f), 30f), Is.False);
        Assert.That(room.IsCoveredBy(RoomInView.Farthest, (0f, 0f, 0f), 30f), Is.False);
    }

    [TestCase(StormPicture.Small, true, false)]
    [TestCase(0.6f, true, true)]
    [TestCase(0.6f, false, false)]
    public void Picture_OnlyWhatIsLargeEnough_AndOnlyFromInside(float size, bool inHouse, bool expected)
    {
        Assert.That(StormPicture.IsInHouse((9.6f, Corner, Corner), size, View(inHouse), Room(), IsCorner),
            Is.EqualTo(expected));
    }

    private static RoomInView Room()
    {
        var room = new RoomInView();
        room.Look(View(true), IsCorner);
        return room;
    }

    private static StormView View(bool inHouse)
    {
        return new StormView((0f, 0f, 0f), (0f, 0f, 1f), (1f, 0f, 0f), (0f, 1f, 0f), (1f, 1f), inHouse);
    }

    private static bool IsCorner(float x, float y, float z)
    {
        return x > 9.7f && y > 9.7f && z < 9.8f;
    }
}
