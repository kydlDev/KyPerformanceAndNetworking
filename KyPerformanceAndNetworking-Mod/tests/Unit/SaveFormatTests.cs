// SaveFormatTests.cs - unit tests: a changed save format is noticed, a cloud file takes what it needs (FND-16, SAV-15).

using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Saving.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class SaveFormatTests
{
    private static readonly string[] Steps = { "Write(UInt16)", "Write(Vector3)", "Write(Int32)" };

    [Test]
    public void Print_SameSteps_SameNumber_OtherOrderOrType_Another()
    {
        string print = FormatRules.PrintOf(Steps);
        Assert.That(FormatRules.PrintOf(new[] { "Write(UInt16)", "Write(Vector3)", "Write(Int32)" }),
            Is.EqualTo(print));
        Assert.That(FormatRules.PrintOf(new[] { "Write(Vector3)", "Write(UInt16)", "Write(Int32)" }),
            Is.Not.EqualTo(print));
        Assert.That(FormatRules.PrintOf(new[] { "Write(UInt16)", "Write(Vector3)", "Write(Int64)" }),
            Is.Not.EqualTo(print));
        Assert.That(FormatRules.PrintOf(new[] { "Write(UInt16)", "Write(Vector3)" }), Is.Not.EqualTo(print));
    }

    [Test]
    public void Changed_NamesWhatIsNewAndWhatIsGone()
    {
        var known = new Dictionary<string, string> { ["A.Save"] = "1", ["A.Load"] = "2", ["B.Save"] = "3" };
        Assert.That(FormatRules.Changed(known, name => known[name]), Is.Empty);
        Assert.That(FormatRules.Changed(known, name => name == "B.Save" ? null : known[name]),
            Is.EqualTo(new[] { "B.Save" }));
        Assert.That(FormatRules.Changed(known, _ => "9"), Has.Count.EqualTo(3));
    }

    [TestCase(1000, 1000)]
    [TestCase(1, 1)]
    [TestCase(5000, 4096)]
    public void CloudBlock_NeverMoreThanTheFile(int file, int expected)
    {
        Assert.That(CloudBlock.Size(4096, new byte[file]), Is.EqualTo(expected));
    }

    // the game's own loop with our block: the last piece must always fit
    [TestCase(1)]
    [TestCase(4095)]
    [TestCase(4096)]
    [TestCase(4097)]
    [TestCase(12288)]
    public void CloudBlock_EveryPieceFits(int file)
    {
        const int most = 4096;
        byte[] data = new byte[file];
        int block = CloudBlock.Size(most, data);
        int pieces = file / most + 1;
        int together = 0;
        for (int i = 0; i < pieces; i++)
        {
            int piece = i + 1 == pieces ? file % most : most;
            Assert.That(piece, Is.LessThanOrEqualTo(block));
            together += piece;
        }

        Assert.That(together, Is.EqualTo(file));
    }
}
