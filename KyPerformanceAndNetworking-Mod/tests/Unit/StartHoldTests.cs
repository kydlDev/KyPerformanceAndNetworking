// StartHoldTests.cs - unit tests: how long memory waits while the mods start (SAV-16), and the settings read early.

using KyPerformanceAndNetworking.Features.GameStart.Domain;
using KyPerformanceAndNetworking.Features.Memory.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class StartHoldTests
{
    [TestCase(20000L, 32000L, 2048L)]
    [TestCase(4000L, 16000L, 1000L)]
    [TestCase(1024L, 8000L, 256L)]
    [TestCase(1000L, 8000L, 0L)]
    [TestCase(-1L, 16384L, 1024L)]
    [TestCase(-1L, 2048L, 0L)]
    public void Limit_IsAShareOfWhatIsFree(long free, long all, long expected)
    {
        Assert.That(StartHold.Limit(free, all), Is.EqualTo(expected));
    }

    [Test]
    public void IsOver_WhenTheMenuStays()
    {
        var hold = new StartHold(5d);
        for (int frame = 1; frame < StartHold.MenuFrames; frame++)
        {
            Assert.That(hold.IsOver(true, false, 6d), Is.False);
        }

        Assert.That(hold.IsOver(false, false, 6d), Is.False);
        Assert.That(hold.IsOver(true, false, 6d), Is.False, "it counts anew");
        for (int frame = 2; frame < StartHold.MenuFrames; frame++)
        {
            Assert.That(hold.IsOver(true, false, 6d), Is.False);
        }

        Assert.That(hold.IsOver(true, false, 6d), Is.True);
    }

    [Test]
    public void IsOver_AtOnceInAWorldAndAfterALongTime()
    {
        Assert.That(new StartHold(5d).IsOver(false, true, 5d), Is.True);
        Assert.That(new StartHold(5d).IsOver(false, false, 5d + StartHold.MostSeconds), Is.False);
        Assert.That(new StartHold(5d).IsOver(false, false, 6d + StartHold.MostSeconds), Is.True);
    }

    [TestCase("[General]|Enable Mod = false", false)]
    [TestCase("[General]|Enable Mod = true", true)]
    [TestCase("[Other]|Enable Mod = false", true)]
    [TestCase("[General]|# Enable Mod = false", true)]
    [TestCase("[General]|Enable Mod Too = false", true)]
    [TestCase("[General]|Enable Mod = perhaps", true)]
    [TestCase("", true)]
    public void Choice_IsWhatTheFileSays(string file, bool expected)
    {
        Assert.That(SettingsText.Choice(file.Split('|'), "General", "Enable Mod", true), Is.EqualTo(expected));
    }
}
