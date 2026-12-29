// DebugLogOn.cs - all unit tests run with the debug log on.

using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Reflection;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>
///     All unit tests run with the debug log on. The text of a log line is only made then, so without this a fault in
///     one of them would show up for the first time in the game of somebody who looks for another fault.
/// </summary>
[SetUpFixture]
public class DebugLogOn
{
    private static readonly Type[] Types = TypesOfTheMod();
    private static readonly ConcurrentDictionary<string, bool> Names = new();

    /// <summary>What was written, the newest at the end.</summary>
    internal static ConcurrentQueue<string> Lines { get; } = new();

    internal static void Connect()
    {
        RuleLog.Connect(Write, () => true);
    }

    [OneTimeSetUp]
    public void Begin()
    {
        Connect();
    }

    [OneTimeTearDown]
    public void End()
    {
        Assert.That(Lines, Is.Not.Empty, "the debug log was off");
        Assert.That(Lines, Has.None.Empty);
    }

    /// Whoever looks for a fault searches the log by the name in front, so that must be a class and a method that
    /// exist.
    private static void Write(string line)
    {
        Lines.Enqueue(line);
        int end = line.IndexOf(": returns ", StringComparison.Ordinal);
        string name = end < 0 ? null : line.Substring(0, end);
        if (name != null && !name.Contains(" ") && !Names.GetOrAdd(name, Exists))
        {
            // the next test with the same fault must see it too, not only the first within some seconds
            RuleLog.ForgetPacing();
            throw new AssertionException($"the log line \"{line}\" does not name a class and a method of the mod");
        }
    }

    private static bool Exists(string name)
    {
        const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static |
                                 BindingFlags.Instance;
        string[] parts = name.Split('.');
        return parts.Length > 1 && Types.Any(type => type.Name.Split('`')[0] == parts[0] &&
                                                     type.GetMember(parts[1], any).Length > 0);
    }

    private static Type[] TypesOfTheMod()
    {
        Type[] types;
        try
        {
            types = typeof(RuleLog).Assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            // without the game some of them cannot be loaded; the pure ones always can
            types = ex.Types.Where(type => type != null).ToArray();
        }

        return types;
    }
}
