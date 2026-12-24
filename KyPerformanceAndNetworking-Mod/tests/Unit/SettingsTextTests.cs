// SettingsTextTests.cs - unit tests: a settings file is only written when something is new (STR-21).

using KyPerformanceAndNetworking.Features.GameStart.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class SettingsTextTests
{
    private static readonly string[] File =
    {
        "## Settings file was created by plugin Some Mod v1.2.0", "## Plugin GUID: some.mod", "", "[General]", "",
        "## What it does", "# Setting type: Boolean", "Enable = true", "", "[Keys]", "Open = F5 + LeftShift"
    };

    [TestCase("1.2.0", "General", "Enable", "true", true)]
    [TestCase("", "Keys", "Open", "F5 + LeftShift", true)]
    [TestCase("1.2.1", "General", "Enable", "true", false)]
    [TestCase("1.2.0", "General", "Enable", "false", false)]
    [TestCase("1.2.0", "Keys", "Enable", "true", false)]
    [TestCase("1.2.0", "General", "New One", "3", false)]
    public void SaysAll_OnlyWhenEverySettingIsThere(string version, string section, string key, string value, bool all)
    {
        Assert.That(SettingsText.SaysAll(File, version, new[] { (section, key, value) }), Is.EqualTo(all));
    }

    [Test]
    public void SaysAll_NotForAMissingFile()
    {
        Assert.That(SettingsText.SaysAll(new string[0], "1.0.0", new[] { ("A", "B", "C") }), Is.False);
    }
}
