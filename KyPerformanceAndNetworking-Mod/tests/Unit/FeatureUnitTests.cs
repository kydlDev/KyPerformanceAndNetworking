// FeatureUnitTests.cs - unit tests: a feature starts, stops, stands down and fails alone (FND-03, FND-04).

using System;
using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Execution;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class FeatureUnitTests
{
    private const string Id = "NET-01";
    private int _cleared;
    private List<string> _diary, _warnings;
    private HookRegistry _hooks;
    private FakePatchPart _part;
    private FeatureUnit _unit;

    [SetUp]
    public void MakeUnit()
    {
        _cleared = 0;
        _diary = new List<string>();
        _warnings = new List<string>();
        _hooks = new HookRegistry();
        _part = new FakePatchPart("A", _diary);
        _unit = Make(Id, _part);
    }

    private FeatureUnit Make(string id, params IPatchPart[] parts)
    {
        return new FeatureUnit(id, new PatchGroup(parts), _hooks, () => _cleared++, _warnings.Add);
    }

    [Test]
    public void Constructor_NeedsEverything()
    {
        var group = new PatchGroup(Array.Empty<IPatchPart>());
        Assert.That(() => new FeatureUnit(null, group, _hooks, () => { }, _warnings.Add),
            Throws.InstanceOf<ArgumentNullException>());
        Assert.That(() => new FeatureUnit(Id, null, _hooks, () => { }, _warnings.Add),
            Throws.InstanceOf<ArgumentNullException>());
        Assert.That(() => new FeatureUnit(Id, group, null, () => { }, _warnings.Add),
            Throws.InstanceOf<ArgumentNullException>());
        Assert.That(() => new FeatureUnit(Id, group, _hooks, null, _warnings.Add),
            Throws.InstanceOf<ArgumentNullException>());
        Assert.That(() => new FeatureUnit(Id, group, _hooks, () => { }, null),
            Throws.InstanceOf<ArgumentNullException>());
    }

    [Test]
    public void New_IsOffAndSaysWhy()
    {
        Assert.That(_unit.Id, Is.EqualTo(Id));
        Assert.That(_unit.State, Is.EqualTo(FeatureState.Off));
        Assert.That(_unit.Reason, Is.Not.Empty);
    }

    [Test]
    public void OffOnPurpose_OnlyWithoutAWishOrWithAnotherMod()
    {
        Assert.That(_unit.PartNames, Is.EqualTo(new[] { "A" }));
        Assert.That(_unit.OffOnPurpose, Is.True, "the settings do not ask for it");
        _unit.Wanted = true;
        Assert.That(_unit.OffOnPurpose, Is.False, "asked for and not attached is a fault");
        _unit.Signal(FeatureSignal.SwitchedOn, null);
        Assert.That(_unit.OffOnPurpose, Is.False);
        _unit.Signal(FeatureSignal.ConflictFound, "another mod");
        Assert.That(_unit.OffOnPurpose, Is.True);
    }

    [Test]
    public void OffOnPurpose_NeverAfterAnError()
    {
        _unit.Signal(FeatureSignal.SwitchedOn, null);
        _unit.Signal(FeatureSignal.ErrorThrown, "broken");
        Assert.That(_unit.OffOnPurpose, Is.False);
    }

    [Test]
    public void SwitchedOn_AttachesAndOwnsItsMethods()
    {
        Assert.That(_unit.Signal(FeatureSignal.SwitchedOn, null), Is.EqualTo(FeatureState.On));
        Assert.That(_hooks.OwnerOf("Game.A"), Is.EqualTo(Id));
        Assert.That(_diary, Is.EqualTo(new[] { "+A" }));
        Assert.That(_unit.Reason, Is.EqualTo("every patch is attached"));
        Assert.That(_warnings, Is.Empty);
    }

    [Test]
    public void SwitchedOff_RemovesClearsAndReleases()
    {
        _unit.Signal(FeatureSignal.SwitchedOn, null);
        Assert.That(_unit.Signal(FeatureSignal.SwitchedOff, null), Is.EqualTo(FeatureState.Off));
        Assert.That(_diary, Is.EqualTo(new[] { "+A", "-A" }));
        Assert.That(_hooks.Count, Is.Zero);
        Assert.That(_cleared, Is.EqualTo(1));
        Assert.That(_warnings, Is.Empty);
    }

    [Test]
    public void SwitchedOn_ThePatchDoesNotFit_FailsAloneAndSaysItOnce()
    {
        _part.Fits = false;
        Assert.That(_unit.Signal(FeatureSignal.SwitchedOn, null), Is.EqualTo(FeatureState.Failed));
        Assert.That(_hooks.Count, Is.Zero);
        Assert.That(_unit.Reason, Does.Contain("A does not fit"));
        _unit.Signal(FeatureSignal.SwitchedOn, null);
        Assert.That(_warnings, Has.Count.EqualTo(1));
        Assert.That(_warnings[0], Does.StartWith(Id));
    }

    [Test]
    public void SwitchedOn_TheMethodHasAnOwner_FailsWithoutTouchingTheGame()
    {
        _unit.Signal(FeatureSignal.SwitchedOn, null);
        FeatureUnit other = Make("NET-03", new FakePatchPart("A", _diary));
        Assert.That(other.Signal(FeatureSignal.SwitchedOn, null), Is.EqualTo(FeatureState.Failed));
        Assert.That(_diary, Is.EqualTo(new[] { "+A" }));
        Assert.That(_hooks.OwnerOf("Game.A"), Is.EqualTo(Id));
        Assert.That(other.Reason, Does.Contain($"Game.A belongs to {Id}"));
        Assert.That(_unit.State, Is.EqualTo(FeatureState.On));
    }

    [Test]
    public void ErrorThrown_RemovesThePatchesAndNamesTheErrorOnce()
    {
        _unit.Signal(FeatureSignal.SwitchedOn, null);
        Assert.That(_unit.Signal(FeatureSignal.ErrorThrown, "NullReferenceException"), Is.EqualTo(FeatureState.Failed));
        _unit.Signal(FeatureSignal.ErrorThrown, "again");
        Assert.That(_diary, Is.EqualTo(new[] { "+A", "-A" }));
        Assert.That(_warnings, Is.EqualTo(new[]
        {
            "NET-01 is off: an unexpected error: NullReferenceException. Everything else goes on."
        }));
    }

    [Test]
    public void ConflictFound_StandsDownAndIsAskedAgainInTheNextWorld()
    {
        _unit.Signal(FeatureSignal.SwitchedOn, null);
        Assert.That(_unit.Signal(FeatureSignal.ConflictFound, "other.mod"), Is.EqualTo(FeatureState.StoodDown));
        Assert.That(_warnings, Has.Count.EqualTo(1));
        Assert.That(_unit.Signal(FeatureSignal.WorldClosed, null), Is.EqualTo(FeatureState.Off));
        Assert.That(_unit.Signal(FeatureSignal.SwitchedOn, null), Is.EqualTo(FeatureState.On));
        Assert.That(_warnings, Has.Count.EqualTo(1));
    }

    [Test]
    public void WorldClosed_KeepsThePatchesAndClears()
    {
        _unit.Signal(FeatureSignal.SwitchedOn, null);
        for (int world = 1; world <= 5; world++)
        {
            Assert.That(_unit.Signal(FeatureSignal.WorldClosed, null), Is.EqualTo(FeatureState.On));
            Assert.That(_cleared, Is.EqualTo(world));
        }

        Assert.That(_diary, Is.EqualTo(new[] { "+A" }));
    }

    [Test]
    public void SwitchedOff_APatchIsStuck_WarnsWithItsName()
    {
        _unit.Signal(FeatureSignal.SwitchedOn, null);
        _part.ComesOff = false;
        _unit.Signal(FeatureSignal.SwitchedOff, null);
        Assert.That(_warnings, Is.EqualTo(new[]
        {
            "NET-01: could not remove A. Restart the game to be rid of it."
        }));
    }

    [Test]
    public void FindRival_NamesTheOtherMod()
    {
        Assert.That(_unit.FindRival(), Is.Null);
        _part.Rival = "other.mod changes Game.A";
        Assert.That(_unit.FindRival(), Is.EqualTo("other.mod changes Game.A"));
    }

    [Test]
    public void OnAndOffTenTimes_LeavesNothingBehind()
    {
        for (int round = 0; round < 10; round++)
        {
            Assert.That(_unit.Signal(FeatureSignal.SwitchedOn, null), Is.EqualTo(FeatureState.On));
            Assert.That(_unit.Signal(FeatureSignal.SwitchedOff, null), Is.EqualTo(FeatureState.Off));
        }

        Assert.That(_hooks.Count, Is.Zero);
        Assert.That(_diary, Has.Count.EqualTo(20));
    }
}
