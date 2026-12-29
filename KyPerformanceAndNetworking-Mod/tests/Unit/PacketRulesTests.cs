// PacketRulesTests.cs - unit tests: the lane of a message, and how much is read in a frame (NET-13, NET-20).

using System;
using System.Linq;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>Unit tests: the lane of a message, and how much is read in a frame (NET-13, NET-20).</summary>
[TestFixture]
internal sealed class PacketRulesTests
{
    private const int Own = 77;
    private static readonly int[] Alone = { 5 };

    [Test]
    public void OnlySignsOfLife_AndMessagesThatStandAlone_GoFirst()
    {
        Assert.That(LaneRules.Of(Packet(0, 1), Own, Alone), Is.EqualTo(LaneRules.Small));
        Assert.That(LaneRules.Of(Packet(Own, 4, 5), Own, Alone), Is.EqualTo(LaneRules.Small));
        Assert.That(LaneRules.Of(Packet(Own, 4, 6), Own, Alone), Is.EqualTo(LaneRules.Usual));
        Assert.That(LaneRules.Of(Packet(8, 4, 5), Own, Alone), Is.EqualTo(LaneRules.Usual));
        Assert.That(LaneRules.Of(Packet(Own), Own, Alone), Is.EqualTo(LaneRules.Usual));
        Assert.That(LaneRules.Of(new byte[] { 0, 0 }, Own, Alone), Is.EqualTo(LaneRules.Usual));
    }

    [TestCase(1d, 5, 0, false, true)]
    [TestCase(7d, 5, 0, false, false)]
    [TestCase(7d, 0, 0, false, true)]
    [TestCase(7d, 5, 20, false, true)]
    [TestCase(7d, 5, 0, true, true)]
    public void MayRead_ALittleInEveryFrame_AndNeverStops(double spent, int read, int waited, bool loading, bool may)
    {
        Assert.That(ReceiveShare.MayRead(spent, read, waited, loading), Is.EqualTo(may));
    }

    private static byte[] Packet(params int[] numbers)
    {
        return numbers.SelectMany(BitConverter.GetBytes).ToArray();
    }
}
