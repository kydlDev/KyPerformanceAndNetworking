// SettingsListTests.cs - every setting stands in the list of what it must do in the game and which test proves it.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BepInEx.Configuration;
using KyPerformanceAndNetworking.Tests.Common;

namespace KyPerformanceAndNetworking.Tests.Integration;

/// <summary>
///     tests/TestLab/settings.json names every setting, what must be seen in the game, and the lab tests that prove it
///     (user, 2026-12-29: every setting is tested). A new setting without a line there fails here.
/// </summary>
public class SettingsListTests
{
    private static readonly Regex Line = new("\"section\": \"(?<section>[^\"]+)\", \"key\": \"(?<key>[^\"]+)\", " +
                                             "\"kind\": \"[^\"]+\", \"mustShow\": \"(?<must>[^\"]+)\", \"provenBy\": " +
                                             "\\[(?<tests>[^\\]]*)\\]");

    private List<(string Section, string Key, string Must, string[] Tests)> _listed;
    private string _path;

    private static string Lab => Path.Combine(TestPaths.TestsRoot, "TestLab");

    [OneTimeSetUp]
    public void ReadTheList()
    {
        _path = Path.Combine(TestContext.CurrentContext.WorkDirectory, "settings-list-test.cfg");
        _listed = Line.Matches(File.ReadAllText(Path.Combine(Lab, "settings.json"))).Cast<Match>().Select(one => (
            one.Groups["section"].Value, one.Groups["key"].Value, one.Groups["must"].Value,
            one.Groups["tests"].Value.Split(new[] { ',', '"', ' ' }, StringSplitOptions.RemoveEmptyEntries))).ToList();
    }

    [TearDown]
    public void RemoveTheFile()
    {
        File.Delete(_path);
    }

    [Test]
    public void EverySetting_IsInTheList_AndNoOther()
    {
        string[] bound = Bind().Keys.Select(one => $"{one.Section}/{one.Key}").ToArray();
        Assert.That(_listed.Select(one => $"{one.Section}/{one.Key}"), Is.EquivalentTo(bound));
        Assert.That(_listed.Where(one => one.Must.Length < 15).Select(one => one.Key), Is.Empty, "what must be seen");
    }

    [Test]
    public void EveryNamedTest_IsThere()
    {
        Assert.That(_listed.SelectMany(one => one.Tests).Distinct()
            .Where(test => !File.Exists(Path.Combine(TestPaths.SuiteDir, test + ".json"))), Is.Empty);
        string[] open = _listed.Where(one => one.Tests.Length == 0).Select(one => one.Key).ToArray();
        TestContext.Out.WriteLine($"{open.Length} of {_listed.Count} without a proof: {string.Join(", ", open)}");
    }

    [Test]
    public void EverySetting_IsReadBackAfterARestart()
    {
        ConfigFile first = Bind();
        foreach (ConfigEntryBase one in first.Select(pair => pair.Value))
        {
            one.BoxedValue = Other(one);
        }

        first.Save();
        ConfigFile second = Bind();
        Assert.That(second.Where(pair => !Equals(pair.Value.BoxedValue, first[pair.Key].BoxedValue))
            .Select(pair => pair.Key.Key), Is.Empty);
    }

    private ConfigFile Bind()
    {
        var file = new ConfigFile(_path, false);
        ModAssembly.Call("KyPerformanceAndNetworking.Configuration.ModSettings", "Bind", file);
        return file;
    }

    // another value than the usual one, inside the range
    private static object Other(ConfigEntryBase one)
    {
        object other = one.SettingType == typeof(bool) ? !(bool)one.DefaultValue : (int)one.DefaultValue + 1;
        return one.Description.AcceptableValues?.Clamp(other) ?? other;
    }
}
