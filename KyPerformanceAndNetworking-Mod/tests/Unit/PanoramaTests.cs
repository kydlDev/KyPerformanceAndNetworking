// PanoramaTests.cs - unit tests: what will be seen comes first behind a loading screen (STR-31).

using System.Linq;
using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class PanoramaTests
{
    private const int Many = 1000;
    private Panorama _picture;

    [SetUp]
    public void SetUp()
    {
        _picture = new Panorama();
        _picture.Clear();
    }

    [Test]
    public void ALargeWallHidesWhatIsRightBehindIt_AndNotTheHouseBesideIt()
    {
        _picture.Add(0f, 0f, 20f, 4f);
        _picture.Add(0f, 0f, 30f, 1f);
        _picture.Add(30f, 0f, 60f, 2f);

        Assert.That(_picture.Seen(Many), Is.EqualTo(new[] { 0, 2 }));
    }

    [Test]
    public void TheOrderInWhichTheyComeDoesNotMatter()
    {
        _picture.Add(0f, 0f, 30f, 1f);
        _picture.Add(0f, 0f, 20f, 4f);

        Assert.That(_picture.Seen(Many), Is.EqualTo(new[] { 1 }));
    }

    [TestCase(0f, 50f)]
    [TestCase(0f, -50f)]
    [TestCase(50f, 0f)]
    [TestCase(-50f, 0f)]
    [TestCase(-0.1f, -50f)]
    [TestCase(0.1f, -50f)]
    public void EveryDirectionCounts_BecauseHeCanTurn(float east, float north)
    {
        _picture.Add(east, 3f, north, 1f);

        Assert.That(_picture.Seen(Many), Is.EqualTo(new[] { 0 }));
    }

    [Test]
    public void TheLargestInThePictureComeFirst_AndNotMoreThanAsked()
    {
        _picture.Add(100f, 0f, 0f, 2f);
        _picture.Add(0f, 0f, 20f, 2f);
        _picture.Add(-50f, 0f, 0f, 2f);

        Assert.That(_picture.Seen(2), Is.EqualTo(new[] { 1, 2 }));
    }

    [Test]
    public void WhatHeStandsIn_OrFarAboveHim_IsNotInThePicture()
    {
        _picture.Add(0f, 0f, 0f, 2f);
        _picture.Add(0f, 500f, 1f, 1f);

        Assert.That(_picture.Seen(Many), Is.Empty);
        Assert.That(_picture.Count, Is.EqualTo(2));
    }

    [Test]
    public void AfterClear_NothingIsLeft()
    {
        _picture.Add(0f, 0f, 20f, 4f);
        _picture.Clear();

        Assert.That(_picture.Count, Is.Zero);
        Assert.That(_picture.Seen(Many).Any(), Is.False);
    }
}
