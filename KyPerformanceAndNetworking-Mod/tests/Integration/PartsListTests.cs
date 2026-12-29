// PartsListTests.cs - every part of the mod stands in the list of what must be measured and which test proves it.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using KyPerformanceAndNetworking.Tests.Common;

namespace KyPerformanceAndNetworking.Tests.Integration;

/// <summary>
///     tests/TestLab/parts.json names every part, what must be measured or seen in the game, and the lab tests that
///     show it (user, 2026-12-29: no estimates, everything the mod does is tested). A new part without a line fails.
/// </summary>
public class PartsListTests
{
    private static readonly Regex Made = new(@"FeatureUnits\.Make\(\s*""([^""]+)""");

    private static readonly Regex Line =
        new("\"id\": \"(?<id>[^\"]+)\", \"mustShow\": \"(?<must>[^\"]+)\", \"provenBy\": \\[(?<tests>[^\\]]*)\\]");

    private static List<(string Id, string Must, string[] Tests)> Listed()
    {
        return Line.Matches(File.ReadAllText(Path.Combine(TestPaths.TestsRoot, "TestLab", "parts.json"))).Cast<Match>()
            .Select(one => (one.Groups["id"].Value, one.Groups["must"].Value,
                one.Groups["tests"].Value.Split(new[] { ',', '"', ' ' }, StringSplitOptions.RemoveEmptyEntries)))
            .ToList();
    }

    [Test]
    public void EveryPart_IsInTheList_AndNoOther()
    {
        var parts = Directory.GetFiles(TestPaths.Src, "*.cs", SearchOption.AllDirectories)
            .SelectMany(file => Made.Matches(File.ReadAllText(file)).Cast<Match>().Select(one => one.Groups[1].Value))
            .Distinct().ToList();
        Assert.That(parts, Is.Not.Empty);
        Assert.That(Listed().Select(one => one.Id), Is.EquivalentTo(parts));
        Assert.That(Listed().Where(one => one.Must.Length < 25).Select(one => one.Id), Is.Empty, "what is measured");
    }

    [Test]
    public void EveryNamedTest_IsThere()
    {
        Assert.That(Listed().SelectMany(one => one.Tests).Distinct()
            .Where(test => !File.Exists(Path.Combine(TestPaths.SuiteDir, test + ".json"))), Is.Empty);
        string[] open = Listed().Where(one => one.Tests.Length == 0).Select(one => one.Id).ToArray();
        TestContext.Out.WriteLine($"{open.Length} of {Listed().Count} without a proof: {string.Join(", ", open)}");
    }
}
