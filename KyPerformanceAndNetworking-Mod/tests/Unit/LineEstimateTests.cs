// LineEstimateTests.cs - unit tests: the window follows two equal readings, and others see the game's backlog (NET-03).

using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class LineEstimateTests
{
    // what the game itself refuses to go beyond before it sends again, and what settings senders wait for
    private const int GameSendsBelow = SendRules.GameWindow - 2048;
    private const int SettingsSendersWaitFor = 10000;

    [Test]
    public void Read_OneReading_ChangesNothing_TwoDo()
    {
        var line = new LineEstimate();
        Assert.That(line.Read(0d, 150, 1f), Is.EqualTo(SendRules.GameWindow));
        Assert.That(line.Read(1d, 150, 1f), Is.EqualTo(SendRules.Window(150, 150, 1f)));
        Assert.That(line.Read(2d, 150, 0.5f), Is.EqualTo(SendRules.Window(150, 150, 1f)));
        Assert.That(line.Read(3d, 150, 0.5f), Is.EqualTo(SendRules.GameWindow));
    }

    [Test]
    public void LowestPing_IsKeptForTwoPeriods()
    {
        var line = new LineEstimate();
        line.Read(0d, 50, 1f);
        line.Read(31d, 120, 1f);
        Assert.That(line.LowestPing, Is.EqualTo(50));
        line.Read(62d, 120, 1f);
        Assert.That(line.LowestPing, Is.EqualTo(120));
    }

    [Test]
    public void IsDue_FourTimesASecond()
    {
        var line = new LineEstimate();
        Assert.That(line.IsDue(0d), Is.True);
        line.Read(0d, 50, 1f);
        Assert.That(line.IsDue(0.2d), Is.False);
        Assert.That(line.IsDue(0.25d), Is.True);
    }

    [Test]
    public void Reported_TheGamesOwnRuleFillsTheLargerWindow_AndNobodyWaitsForEver()
    {
        var line = new LineEstimate();
        line.Read(0d, 400, 1f);
        line.Read(1d, 400, 1f);
        Assert.That(line.Window, Is.EqualTo(SendRules.LargestWindow));
        int real = 0;
        while (line.Reported(real) <= GameSendsBelow)
        {
            real += SendRules.GameWindow - line.Reported(real);
        }

        Assert.That(real, Is.EqualTo(line.Window).Within(2048));
        Assert.That(line.Reported(real - 2048), Is.LessThan(SettingsSendersWaitFor));
        Assert.That(line.Reported(0), Is.Zero);
    }

    [Test]
    public void Reported_WithTheGamesWindow_IsTheTruth()
    {
        Assert.That(new LineEstimate().Reported(7000), Is.EqualTo(7000));
    }
}
