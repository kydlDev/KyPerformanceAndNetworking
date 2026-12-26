// KindZonesTests.cs - unit tests: a search for one kind misses no zone that the game would find (NET-37).

using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class KindZonesTests
{
    private const int Portal = 7;
    private readonly List<string> _search = new();
    private KindZones _zones;

    [SetUp]
    public void SetUp()
    {
        _zones = new KindZones();
    }

    private void LearnAll(params uint[] found)
    {
        Assert.That(_zones.Follows(Portal, _search, 0), Is.True);
        foreach (uint zone in found)
        {
            _zones.Note(Portal, zone);
        }

        _zones.Learned(Portal, 1000, true);
    }

    [Test]
    public void AfterOneSearch_ItKnowsTheZones_InTheOrderOfTheWorld()
    {
        LearnAll(500, 3, 90);
        Assert.That(_zones.Knows(Portal), Is.True);
        Assert.That(_zones.From(Portal, 0, 10), Is.EqualTo(new uint[] { 3, 90, 500 }));
        Assert.That(_zones.From(Portal, 4, 1), Is.EqualTo(new uint[] { 90 }));
    }

    [Test]
    public void WhatAppearsDuringTheFirstSearch_IsKnownToo()
    {
        _zones.Follows(Portal, _search, 0);
        _zones.Learned(Portal, 400, false);
        _zones.Note(Portal, 2);
        Assert.That(_zones.Knows(Portal), Is.False);
        Assert.That(_zones.Follows(Portal, _search, 400), Is.True);
        _zones.Learned(Portal, 1000, true);
        Assert.That(_zones.From(Portal, 0, 10), Is.EqualTo(new uint[] { 2 }));
    }

    [Test]
    public void AGap_OrAnotherSearch_IsNotLearnedFrom()
    {
        _zones.Follows(Portal, _search, 0);
        _zones.Learned(Portal, 400, false);
        Assert.That(_zones.Follows(Portal, _search, 800), Is.False);
        Assert.That(_zones.Follows(Portal, new List<string>(), 400), Is.False);
        Assert.That(_zones.Follows(99, _search, 5), Is.False);
    }

    [Test]
    public void AZoneWithoutIt_IsLeftOut_UntilItComesBack()
    {
        LearnAll(3, 90);
        _zones.Empty(Portal, 3);
        Assert.That(_zones.Has(Portal, 3), Is.False);
        _zones.Note(Portal, 3);
        Assert.That(_zones.From(Portal, 0, 10), Is.EqualTo(new uint[] { 3, 90 }));
    }

    [Test]
    public void AfterAMistake_TheGameSearchesThisKindForGood()
    {
        LearnAll(3);
        _zones.Refuse(Portal);
        Assert.That(_zones.Knows(Portal), Is.False);
        Assert.That(_zones.Follows(Portal, _search, 0), Is.False);
        _zones.Clear();
        Assert.That(_zones.Follows(Portal, _search, 0), Is.True);
    }

    [Test]
    public void KindsNobodyAsksFor_CostNothing()
    {
        _zones.Note(Portal, 5);
        Assert.That(_zones.Count, Is.Zero);
        Assert.That(_zones.From(Portal, 0, 10), Is.Empty);
    }
}
