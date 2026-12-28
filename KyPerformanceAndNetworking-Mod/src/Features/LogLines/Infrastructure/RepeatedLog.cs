// RepeatedLog.cs - Asks for each line of the log whether it is written (FND-18).

using System;
using BepInEx.Logging;
using KyPerformanceAndNetworking.Features.LogLines.Domain;

namespace KyPerformanceAndNetworking.Features.LogLines.Infrastructure;

/// <summary>
///     Asks for each line of the log whether it is written (FND-18). Works in front of the two ILogListener of BepInEx
///     that write the file and the console; every other listener, such as a test tool that counts errors, still gets
///     each line. So nothing here may write a line itself: <see cref="LogReport" /> does that.
/// </summary>
internal static class RepeatedLog
{
    private const LogLevel Faults = LogLevel.Fatal | LogLevel.Error | LogLevel.Warning;

    /// <summary>What was seen since the mod was switched on.</summary>
    internal static RepeatedLines Lines { get; } = new();

    /// <summary>An error of our own; from then on every line is written.</summary>
    internal static Exception Fault { get; private set; }

    internal static bool IsWritten(LogEventArgs line)
    {
        bool written = true;
        try
        {
            written = Fault != null || (line.Level & Faults) == LogLevel.None ||
                      Lines.IsNew(line, line.Source?.SourceName, line.Level.ToString(), line.Data?.ToString());
        }
        catch (Exception ex)
        {
            Fault = ex;
        }

        return written;
    }

    internal static void Begin()
    {
        Fault = null;
        Lines.Forget();
    }
}
