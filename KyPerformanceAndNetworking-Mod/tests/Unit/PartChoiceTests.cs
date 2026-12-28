// PartChoiceTests.cs - unit tests: which parts does the command line of the game leave out or add? (FND-19)

using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class PartChoiceTests
{
    [TestCase("valheim.exe", "")]
    [TestCase("valheim.exe -kypan-off smoke", "smoke-")]
    [TestCase("valheim.exe -kypan-on meshes", "meshes+")]
    [TestCase("valheim.exe -kypan-on smoke -kypan-off all", "all- smoke+", Description = "off always comes first")]
    [TestCase("valheim.exe -KYPAN-OFF Smoke,SOUNDS -console", "smoke- sounds-")]
    [TestCase("valheim.exe -kypan-off smoke,,shadows,", "smoke- shadows-")]
    [TestCase("valheim.exe -kypan-off smoke -kypan-off sounds", "sounds-", Description = "the last one counts")]
    [TestCase("valheim.exe -kypan-off", "", Description = "nothing stands behind it")]
    public void Of_ReadsTheNamesBehindBothMarks(string line, string expected)
    {
        string told = string.Join(" ", PartChoice.Of(line.Split(' ')).Select(one => one.Part + (one.On ? "+" : "-")));
        Assert.That(told, Is.EqualTo(expected));
    }

    [Test]
    public void Of_ANameWithSpacesAroundIt_IsTheSameName()
    {
        Assert.That(PartChoice.Of(new[] { PartChoice.OffMark, " smoke , sounds " }),
            Is.EqualTo(new[] { ("smoke", false), ("sounds", false) }));
    }
}
