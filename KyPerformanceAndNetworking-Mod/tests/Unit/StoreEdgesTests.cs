// StoreEdgesTests.cs - unit tests: the store on the disk, its waiting files, names and other cores, when something
// fails.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Execution;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>
///     Unit tests: the store on the disk, its waiting files, names and other cores, also when something fails.
/// </summary>
[TestFixture]
internal sealed class StoreEdgesTests
{
    [SetUp]
    public void Prepare()
    {
        _folder = Path.Combine(TestContext.CurrentContext.WorkDirectory, "edges-" + Guid.NewGuid().ToString("N"));
        Notes();
    }

    [TearDown]
    public void Clean()
    {
        LeftAlone.Clear();
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, true);
        }

        File.Delete(_folder);
    }

    private const int Patience = 5000;
    private static readonly DateTime Now = new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero).UtcDateTime;
    private readonly object _gate = new();
    private string _folder;

    private static List<string> Notes()
    {
        var notes = new List<string>();
        while (ThreadNotes.TryTake(out (bool Warns, string Line) note))
        {
            notes.Add(note.Line);
        }

        return notes;
    }

    // something that takes a while; nothing can be waited for here
    private static void Work(int ms)
    {
        SpinWait.SpinUntil(() => false, ms);
    }

    private string PathOf(string key)
    {
        return Path.Combine(_folder, key + ".kyb");
    }

    // files of 100 bytes, the first one is the oldest
    private void Fill(int count)
    {
        Directory.CreateDirectory(_folder);
        for (int i = 0; i < count; i++)
        {
            File.WriteAllBytes(PathOf($"old{i:00}"), new byte[100]);
            File.SetLastWriteTimeUtc(PathOf($"old{i:00}"), Now.AddDays(i - 100));
        }
    }

    [Test]
    public void DiskStore_WhatWasRead_CountsAsUsedNow()
    {
        using (var store = new DiskStore(_folder, 1000000, () => Now))
        {
            store.Write("block", new byte[10]);
        }

        using (var store = new DiskStore(_folder, 1000000, () => Now.AddDays(3d)))
        {
            store.Read("block");
        }

        Assert.That(File.GetLastWriteTimeUtc(PathOf("block")), Is.EqualTo(Now.AddDays(3d)));
    }

    [Test]
    public void DiskStore_AFileThatNobodyMayRead_IsToldAndMadeAgain()
    {
        Fill(1);
        using var store = new DiskStore(_folder, 1000000, () => Now);
        using (File.Open(PathOf("old00"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.That(store.Read("old00"), Is.Null);
        }

        Assert.That(Notes(), Has.Some.Contains("DiskStore.Read: made again").And.Some.Contains("IOException"));
    }

    [Test]
    public void DiskStore_WritesWhileItIsOpen_AndEndsWithTheGame()
    {
        var store = new DiskStore(_folder, 1000000, () => Now);
        Assert.That(SpinWait.SpinUntil(() => Directory.Exists(_folder), Patience), Is.True);
        Work(100);
        store.Write("block", new byte[10]);
        Assert.That(SpinWait.SpinUntil(() => File.Exists(PathOf("block")), Patience), Is.True);
        store.Dispose();
        Assert.That(store.Works, Is.False);
    }

    [Test]
    public void DiskStore_OneFileThatFails_DoesNotStopTheNext()
    {
        Directory.CreateDirectory(_folder);
        using (File.Create(PathOf("bad") + ".tmp"))
        {
            using (var store = new DiskStore(_folder, 1000000, () => Now))
            {
                store.Write("bad", new byte[10]);
                store.Write("good", new byte[10]);
            }
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(File.Exists(PathOf("bad")), Is.False);
            Assert.That(File.Exists(PathOf("good")), Is.True);
            Assert.That(Notes(), Has.Some.Contains("DiskStore.Put: not stored"));
        }
    }

    [Test]
    public void DiskStore_WithoutAFolder_TellsIt_AndTheGameGoesOn()
    {
        File.WriteAllBytes(_folder, new byte[1]);
        using (var store = new DiskStore(_folder, 1000000, () => Now))
        {
            store.Write("block", new byte[10]);
        }

        Assert.That(Notes(), Has.Some.Contains("DiskStore.Work: nothing more is stored"));
    }

    [Test]
    public void DiskStore_WritesOverAFileOfAnEarlierGame()
    {
        Fill(1);
        using (var store = new DiskStore(_folder, 1000000, () => Now))
        {
            store.Write("old00", new byte[] { 1, 2, 3 });
        }

        using (var store = new DiskStore(_folder, 1000000, () => Now))
        {
            Assert.That(store.Read("old00"), Is.EqualTo(new byte[] { 1, 2, 3 }));
        }
    }

    [Test]
    public void DiskStore_BelowItsLimit_KeepsEverythingAtTheStart()
    {
        Fill(9);
        new DiskStore(_folder, 1000, () => Now).Dispose();
        Assert.That(Directory.GetFiles(_folder), Has.Length.EqualTo(9));
    }

    [Test]
    public void DiskStore_AboveItsLimit_KeepsTheNewestThreeQuarters()
    {
        Fill(12);
        new DiskStore(_folder, 1000, () => Now).Dispose();
        Assert.That(Directory.GetFiles(_folder).Select(Path.GetFileNameWithoutExtension),
            Is.EquivalentTo(Enumerable.Range(5, 7).Select(i => $"old{i:00}")));
    }

    [Test]
    public void DiskStore_CountsOnWithWhatItKept()
    {
        Fill(12);
        using (var store = new DiskStore(_folder, 1000, () => Now))
        {
            store.Write("one", new byte[200]);
            store.Write("two", new byte[200]);
        }

        Assert.That(new DirectoryInfo(_folder).GetFiles().Sum(file => file.Length), Is.LessThanOrEqualTo(750));
    }

    [Test]
    public void WriteQueue_TakesEachNameOnce_AndNotMoreThanItMay()
    {
        var queue = new WriteQueue(100);
        byte[] first = new byte[40];
        using (Assert.EnterMultipleScope())
        {
            Assert.That(queue.IsEmpty, Is.True);
            Assert.That(queue.Next().Key, Is.Null);
            Assert.That(queue.Add("a", first), Is.True);
            Assert.That(queue.Add("a", new byte[1]), Is.False, "the same name");
            Assert.That(queue.Add("b", new byte[60]), Is.True, "exactly full");
            Assert.That(queue.Add("c", new byte[1]), Is.False, "too much");
            Assert.That(queue.Waiting, Is.EqualTo(100));
            Assert.That(queue.Next(), Is.EqualTo(("a", first)));
            Assert.That(queue.Waiting, Is.EqualTo(60));
            Assert.That(queue.Add("c", new byte[1]), Is.True, "there is room again");
            Assert.That(queue.Next().Key, Is.EqualTo("b"));
            Assert.That(queue.Next().Key, Is.EqualTo("c"));
            Assert.That(queue.IsEmpty, Is.True);
            Assert.That(queue.Waiting, Is.EqualTo(0));
        }
    }

    // stored files keep their names: these were calculated apart from the mod
    [Test]
    public void ContentKey_IsTheSameInEveryVersion()
    {
        var key = new ContentKey();
        key.Add(1u);
        string first = key.ToString();
        key.Add(4000000000u);
        string second = key.ToString();
        var all = new ContentKey();
        all.Add(7u);
        all.Add(key);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(first, Is.EqualTo("11414b46fcadedcabc184f1863649cd3"));
            Assert.That(second, Is.EqualTo("7f89dde0d0c2cc0be592495490dce22d"));
            Assert.That(all.ToString(), Is.EqualTo("4a562b426d451446589c43cf6f3d1b0b"));
        }
    }

    // the first numbers of the published way of calculating (SplitMix64) for the start 0
    [Test]
    public void Dice_ThrowTheKnownRow()
    {
        var dice = new Dice(0);
        ulong[] known = { 0xE220A8397B1DCDAFUL, 0x6E789E6AA1B965F4UL, 0x06C45D188009454FUL };
        Assert.That(known.Select(_ => dice.Throw()).ToArray(),
            Is.EqualTo(known.Select(one => (one >> 11) / 9007199254740992d).ToArray()));
    }

    [Test]
    public void LeftAlone_NothingIsLeft_AfterClear()
    {
        LeftAlone.Add(5);
        LeftAlone.Clear();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(LeftAlone.Has(5), Is.False);
            Assert.That(LeftAlone.Count, Is.EqualTo(0));
        }
    }

    [Test]
    public void TravelQueue_NothingIsLeft_AfterClear()
    {
        var queue = new TravelQueue<string>();
        queue.Add("lamp", 5d);
        queue.Clear();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(queue.Count, Is.EqualTo(0));
            Assert.That(queue.Go(1000d), Is.Empty);
        }
    }

    [Test]
    public void WorkCounter_RemembersEverything_AlsoAfterItWasRead()
    {
        var counter = new WorkCounter();
        counter.Count(true);
        counter.Count(true);
        counter.Count(false);
        counter.Count(false);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(counter.IsIdle, Is.False);
            Assert.That(counter.TakeText(), Is.EqualTo("2 done, 2 skipped"));
            Assert.That(counter.IsIdle, Is.True);
            counter.Count(true);
            Assert.That(counter.Ever, Is.EqualTo((3L, 2L)));
        }
    }

    [Test]
    public void Workers_WithFewCores_OneAfterTheOther_AlsoLater()
    {
        var workers = new Workers(4);
        int now = 0, most = 0;
        for (int round = 0; round < 3; round++)
        {
            using var done = new CountdownEvent(4);
            for (int i = 0; i < 4; i++)
            {
                workers.Run(() => Piece(done));
            }

            Assert.That(done.Wait(Patience), Is.True, $"round {round}");
            Work(50);
        }

        Assert.That(most, Is.EqualTo(1));

        void Piece(CountdownEvent done)
        {
            lock (_gate)
            {
                most = Math.Max(most, ++now);
            }

            Work(10);
            lock (_gate)
            {
                now--;
            }

            done.Signal();
        }
    }

    [Test]
    public void Workers_TellAnError()
    {
        var workers = new Workers(4);
        using var done = new CountdownEvent(1);
        workers.Run(() => throw new InvalidOperationException("a test"));
        workers.Run(() => done.Signal());
        Assert.That(done.Wait(Patience), Is.True);
        Assert.That(Notes(), Has.Some.Contains("System.InvalidOperationException: a test"));
    }
}
