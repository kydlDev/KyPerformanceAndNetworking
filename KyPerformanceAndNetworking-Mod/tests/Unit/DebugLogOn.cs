// DebugLogOn.cs - all unit tests run with the debug log on.

using System.Collections.Concurrent;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>
///     All unit tests run with the debug log on. The text of a log line is only made then, so without this a fault in
///     one of them would show up for the first time in the game of somebody who looks for another fault.
/// </summary>
[SetUpFixture]
public class DebugLogOn
{
    /// <summary>What was written, the newest at the end.</summary>
    internal static ConcurrentQueue<string> Lines { get; } = new();

    internal static void Connect()
    {
        RuleLog.Connect(Lines.Enqueue, () => true);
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
}
