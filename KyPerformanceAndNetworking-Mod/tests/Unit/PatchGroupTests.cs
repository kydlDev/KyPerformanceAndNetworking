// PatchGroupTests.cs - unit tests: the patches of a feature are attached as a whole or not at all (FND-04).

using System;
using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Foundation.Execution;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class PatchGroupTests
{
    private List<string> _diary;
    private FakePatchPart _first, _second, _third;
    private PatchGroup _group;

    [SetUp]
    public void MakeGroup()
    {
        _diary = new List<string>();
        _first = new FakePatchPart("A", _diary);
        _second = new FakePatchPart("B", _diary);
        _third = new FakePatchPart("C", _diary);
        _group = new PatchGroup(new[] { _first, _second, _third });
    }

    [Test]
    public void Constructor_NeedsParts()
    {
        Assert.That(() => new PatchGroup(null), Throws.InstanceOf<ArgumentNullException>());
    }

    [Test]
    public void Methods_ListsEveryGameMethodOnce()
    {
        var twice = new PatchGroup(new[] { _first, _first, _second });
        Assert.That(twice.Methods, Is.EqualTo(new[] { "Game.A", "Game.B" }));
    }

    [Test]
    public void Attach_AllFit_AttachesInOrder()
    {
        Assert.That(_group.Attach(), Is.True);
        Assert.That(_diary, Is.EqualTo(new[] { "+A", "+B", "+C" }));
        Assert.That(_group.FailedPart, Is.Null);
    }

    [Test]
    public void Attach_OneDoesNotFit_RemovesItAndThoseBeforeIt()
    {
        _second.Fits = false;
        Assert.That(_group.Attach(), Is.False);
        Assert.That(_diary, Is.EqualTo(new[] { "+A", "+B", "-B", "-A" }));
        Assert.That(_group.FailedPart, Is.EqualTo("B"));
    }

    [Test]
    public void Attach_AgainAfterAFailure_StartsFromTheBeginning()
    {
        _second.Fits = false;
        _group.Attach();
        _diary.Clear();
        _second.Fits = true;
        Assert.That(_group.Attach(), Is.True);
        Assert.That(_diary, Is.EqualTo(new[] { "+A", "+B", "+C" }));
        Assert.That(_group.FailedPart, Is.Null);
    }

    [Test]
    public void Attach_Twice_DoesNotAttachAgain()
    {
        _group.Attach();
        _diary.Clear();
        Assert.That(_group.Attach(), Is.True);
        Assert.That(_diary, Is.Empty);
    }

    [Test]
    public void Detach_OneIsStuck_StillRemovesTheOthersAndNamesIt()
    {
        _group.Attach();
        _diary.Clear();
        _second.ComesOff = false;
        Assert.That(_group.Detach(), Is.False);
        Assert.That(_diary, Is.EqualTo(new[] { "-C", "-B", "-A" }));
        Assert.That(_group.Stuck, Is.EqualTo(new[] { "B" }));
    }

    [Test]
    public void Detach_NothingAttached_IsClean()
    {
        Assert.That(_group.Detach(), Is.True);
        Assert.That(_diary, Is.Empty);
        Assert.That(_group.Stuck, Is.Empty);
    }
}
