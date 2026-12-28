// RecordRulesTests.cs - unit tests: when a far block is drawn from the records of its pieces (REN-36).

using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class RecordRulesTests
{
    [TestCase((int)BlockState.Held, false, 500, 99d, (int)BlockState.Held)]
    [TestCase((int)BlockState.Held, true, 500, 0d, (int)BlockState.Coming)]
    [TestCase((int)BlockState.Coming, false, 1, 99d, (int)BlockState.Coming)]
    [TestCase((int)BlockState.Coming, true, 0, 0.5d, (int)BlockState.Coming)]
    [TestCase((int)BlockState.Coming, false, 0, 1d, (int)BlockState.Real)]
    [TestCase((int)BlockState.Real, true, 0, 9d, (int)BlockState.Real)]
    public void Next_AMeshBecomesRealOnlyWhenNeeded_AndIsRealWhenAllStands(int now, bool needed, int missing,
        double quietFor, int expected)
    {
        Assert.That((int)RecordRules.Next((BlockState)now, needed, missing, quietFor), Is.EqualTo(expected));
    }

    [TestCase(0, 9d, false)]
    [TestCase(1, 9d, true)]
    [TestCase(11, 2d, true)]
    [TestCase(11, 1.9d, false)]
    [TestCase(12, 9d, false)]
    public void IsTooSmall_AFewPieces_WhenNothingMoreComes(int missing, double quietFor, bool expected)
    {
        Assert.That(RecordRules.IsTooSmall(missing, quietFor), Is.EqualTo(expected));
    }

    [TestCase(false, false, 99d, false)]
    [TestCase(true, false, 2d, true)]
    [TestCase(true, false, 1.9d, false)]
    [TestCase(false, true, 0d, true)]
    public void IsOld_EveryChangeAfterAPause_ATooCoarseOneAtOnce(bool changed, bool coarse, double quietFor,
        bool expected)
    {
        Assert.That(RecordRules.IsOld(changed, coarse, quietFor), Is.EqualTo(expected));
    }

    [TestCase(100, 0, 1d, 60f, true, Description = "a far block nobody sees yet")]
    [TestCase(5, 0, 1d, 60f, false, Description = "too few pieces")]
    [TestCase(100, 0, 0.1d, 60f, false, Description = "more records are coming")]
    [TestCase(100, 0, 1d, 20f, false, Description = "the pieces beside him come first anyway")]
    [TestCase(100, 100, 1d, 60f, false, Description = "all of them are shown")]
    [TestCase(200, 100, 1d, 60f, true, Description = "half of it is new")]
    public void IsDue_WhenTheWorkIsWorthIt(int missing, int shown, double quietFor, float metres, bool expected)
    {
        Assert.That(RecordRules.IsDue(missing, shown, quietFor, metres), Is.EqualTo(expected));
    }
}
