// StoreTests.cs - unit tests: the store on the disk, work on other cores, and what asked for work (FND-07, 12, 13).

using System;
using System.IO;
using System.Linq;
using System.Threading;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Execution;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class StoreTests
{
    private static readonly DateTime Now = new DateTimeOffset(2026, 12, 29, 12, 0, 0, TimeSpan.Zero).UtcDateTime;
    private readonly object _gate = new();

    private string _folder;

    [SetUp]
    public void Folder()
    {
        _folder = Path.Combine(TestContext.CurrentContext.WorkDirectory, "store-" + Guid.NewGuid().ToString("N"));
    }

    [TearDown]
    public void Clean()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, true);
        }
    }

    private static byte[] Some(int count, int seed)
    {
        byte[] bytes = new byte[count];
        new Random(seed).NextBytes(bytes);
        return bytes;
    }

    private static byte[] FileOf(byte[] content)
    {
        return StoredBytes.HeadOf(content).Concat(content).ToArray();
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(1023)]
    public void StoredBytes_ComeBack_ExactlyAsTheyWere(int count)
    {
        byte[] content = Some(count, count);
        Assert.That(StoredBytes.Open(FileOf(content)), Is.EqualTo(content));
    }

    [Test]
    public void OneWrongBit_AnywhereInTheFile_IsNoticed()
    {
        byte[] file = FileOf(Some(37, 1));
        for (int bit = 0; bit < file.Length * 8; bit++)
        {
            byte[] damaged = (byte[])file.Clone();
            damaged[bit / 8] ^= (byte)(1 << (bit % 8));
            Assert.That(StoredBytes.Open(damaged), Is.Null, $"bit {bit}");
        }

        Assert.That(StoredBytes.Open(file.Take(file.Length - 1).ToArray()), Is.Null, "cut off");
        Assert.That(StoredBytes.Open(new byte[3]), Is.Null, "no head");
    }

    [Test]
    public void Surplus_IsWhatWasNotUsedForTheLongestTime()
    {
        DateTime day = new DateTimeOffset(2026, 12, 29, 0, 0, 0, TimeSpan.Zero).UtcDateTime;
        (string, long, DateTime)[] files =
        {
            ("old", 40, day), ("new", 40, day.AddDays(2)), ("middle", 40, day.AddDays(1))
        };
        Assert.That(StoreRules.Surplus(files, 80), Is.EqualTo(new[] { "old" }));
        Assert.That(StoreRules.Surplus(files, 120), Is.Empty);
        Assert.That(StoreRules.Surplus(files, 0), Is.EquivalentTo(new[] { "old", "new", "middle" }));
    }

    [Test]
    public void DiskStore_GivesBack_AfterTheGameWasStartedAgain()
    {
        byte[] content = Some(5000, 3);
        using (var store = new DiskStore(_folder, 1000000, () => Now))
        {
            Assert.That(store.Read("block"), Is.Null);
            store.Write("block", content);
        }

        using (var store = new DiskStore(_folder, 1000000, () => Now))
        {
            Assert.That(store.Read("block"), Is.EqualTo(content));
        }

        Assert.That(Directory.GetFiles(_folder), Has.Length.EqualTo(1), "nothing unfinished stays");
    }

    [Test]
    public void DiskStore_ADamagedFile_IsThrownAway()
    {
        Directory.CreateDirectory(_folder);
        string path = Path.Combine(_folder, "block.kyb");
        File.WriteAllBytes(path, Some(100, 4));
        using var store = new DiskStore(_folder, 1000000, () => Now);
        Assert.That(store.Read("block"), Is.Null);
        Assert.That(File.Exists(path), Is.False);
    }

    [Test]
    public void DiskStore_StaysBelowItsLimit()
    {
        using (var store = new DiskStore(_folder, 10000, () => Now))
        {
            for (int i = 0; i < 30; i++)
            {
                store.Write($"block{i}", Some(1000, i));
            }
        }

        Assert.That(new DirectoryInfo(_folder).GetFiles().Sum(file => file.Length), Is.LessThanOrEqualTo(11100));
        Assert.That(Directory.GetFiles(_folder), Is.Not.Empty);
    }

    [Test]
    public void ContentKey_IsTheSame_OnlyForTheSameNumbersInTheSameOrder()
    {
        string Name(params uint[] numbers)
        {
            var key = new ContentKey();
            numbers.ToList().ForEach(number => key.Add(number));
            return key.ToString();
        }

        string once = Name(1, 2, 3), again = Name(1, 2, 3);
        Assert.That(again, Is.EqualTo(once));
        string[] others =
            { Name(), Name(0), Name(0, 0), Name(1, 2), Name(2, 1), Name(1, 2, 3), Name(1, 3, 2), Name(3, 2, 1) };
        Assert.That(others, Is.Unique);
        Assert.That(Enumerable.Range(0, 100000).Select(i => Name((uint)i, 7)).Distinct().Count(), Is.EqualTo(100000));
        Assert.That(others, Has.All.Length.EqualTo(32));
    }

    [TestCase(1, 1)]
    [TestCase(4, 1)]
    [TestCase(5, 3)]
    [TestCase(16, 14)]
    public void Workers_LeaveTwoCoresFree(int cores, int expected)
    {
        Assert.That(Workers.MostAtOnce(cores), Is.EqualTo(expected));
    }

    [Test]
    public void Workers_DoEverything_NeverMoreAtOnce_AndGoOnAfterAnError()
    {
        var workers = new Workers(5);
        int now = 0, most = 0, done = 0;
        using var all = new CountdownEvent(60);
        for (int i = 0; i < 60; i++)
        {
            int number = i;
            workers.Run(() =>
            {
                lock (_gate)
                {
                    most = Math.Max(most, ++now);
                }

                Thread.Yield();
                lock (_gate)
                {
                    now--;
                    done++;
                }

                all.Signal();
                if (number % 7 == 0)
                {
                    throw new InvalidOperationException("a test");
                }
            });
        }

        Assert.That(all.Wait(10000), Is.True);
        Assert.That(done, Is.EqualTo(60));
        Assert.That(most, Is.InRange(1, 3));
    }

    [Test]
    public void WorkTimes_AreAveragesOfEachWay()
    {
        var times = new WorkTimes();
        Assert.That(times.Read, Is.EqualTo((0, 0d)));
        times.Add(false, 10d);
        times.Add(false, 20d);
        times.Add(true, 4d);
        Assert.That(times.Made, Is.EqualTo((2, 15d)));
        Assert.That(times.Read, Is.EqualTo((1, 4d)));
    }

    [Test]
    public void Reasons_TheMostFrequentFirst_AndOnlyOnce()
    {
        var counter = new WorkCounter();
        counter.Because("a new piece");
        counter.Because("a piece is gone");
        counter.Because("a piece is gone");
        Assert.That(counter.TakeReasons(), Is.EqualTo("a piece is gone 2, a new piece 1"));
        Assert.That(counter.TakeReasons(), Is.Empty);
    }
}
