// RecordRulesTests.cs - unit tests: when a far block is drawn from the records of its pieces (REN-36).

using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class RecordRulesTests
{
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
