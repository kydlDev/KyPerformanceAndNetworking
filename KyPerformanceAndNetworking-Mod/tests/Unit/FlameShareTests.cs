// FlameShareTests.cs - unit tests: near flames and small groups burn by themselves, many far ones share (REN-14).

using System.Linq;
using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class FlameShareTests
{
    [TestCase(false, 5f, false, Description = "right in front of you")]
    [TestCase(false, 13f, false, Description = "at the border it stays what it is")]
    [TestCase(true, 13f, true)]
    [TestCase(true, 11f, false)]
    [TestCase(false, 30f, true)]
    public void IsFar_ChangesOnlyOutsideTheBorder(bool shares, float distance, bool expected)
    {
        Assert.That(FlameShare.IsFar(shares, distance), Is.EqualTo(expected));
    }

    [TestCase(0, 1000, -1)]
    [TestCase(FlameShare.Leaders - 1, 1000, -1)]
    [TestCase(FlameShare.Leaders, 1000, 0)]
    [TestCase(FlameShare.Leaders + 3, 1000, 3)]
    [TestCase(20, FlameShare.Least - 1, -1, Description = "too few to be worth it")]
    public void LeaderOf_AFewRunAndTheOthersFollow(int place, int count, int expected)
    {
        Assert.That(FlameShare.LeaderOf(place, count), Is.EqualTo(expected));
    }

    [Test]
    public void LeaderOf_NeighboursNeverBurnAlike()
    {
        int[] leaders = Enumerable.Range(FlameShare.Leaders, 200).Select(i => FlameShare.LeaderOf(i, 1000)).ToArray();
        Assert.That(Enumerable.Range(1, leaders.Length - 1).All(i => leaders[i] != leaders[i - 1]), Is.True);
        Assert.That(leaders.Distinct().Count(), Is.EqualTo(FlameShare.Leaders));
    }
}
