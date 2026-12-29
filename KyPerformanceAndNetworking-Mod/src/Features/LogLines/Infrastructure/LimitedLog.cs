// LimitedLog.cs - The copy of the log in the engine's own log gets half a millisecond in each frame (FND-14). An
// ILogListener never writes a line itself.

using System.Diagnostics;
using System.Linq;
using BepInEx.Logging;

namespace KyPerformanceAndNetworking.Features.LogLines.Infrastructure;

/// <summary>
///     The copy of the log in the engine's own log gets half a millisecond in each frame (FND-14). Warnings and errors
///     are always copied. What is left out is in LogOutput.log.
/// </summary>
internal sealed class LimitedLog : ILogListener
{
    private const double MostMs = 0.5d;
    private const double FrameMs = 16d;
    private const LogLevel Faults = LogLevel.Fatal | LogLevel.Error | LogLevel.Warning;
    private static LimitedLog _one;
    private readonly ILogListener _copy;
    private readonly Stopwatch _frame = Stopwatch.StartNew();
    private readonly Stopwatch _work = new();

    private LimitedLog(ILogListener copy)
    {
        _copy = copy;
    }

    /// <summary>Lines that were not copied.</summary>
    internal static long LeftOut { get; private set; }

    public void LogEvent(object sender, LogEventArgs eventArgs)
    {
        if (_frame.Elapsed.TotalMilliseconds > FrameMs)
        {
            _frame.Restart();
            _work.Reset();
        }

        if ((eventArgs.Level & Faults) != LogLevel.None || _work.Elapsed.TotalMilliseconds < MostMs)
        {
            _work.Start();
            _copy.LogEvent(sender, eventArgs);
            _work.Stop();
        }
        else
        {
            LeftOut++;
        }
    }

    public void Dispose()
    {
        _work.Stop();
    }

    internal static void Begin()
    {
        ILogListener copy = Logger.Listeners.FirstOrDefault(one => one.GetType().Name == "UnityLogListener");
        if (_one == null && copy != null)
        {
            _one = new LimitedLog(copy);
            Logger.Listeners.Add(_one);
            Logger.Listeners.Remove(copy);
        }
    }

    internal static void End()
    {
        if (_one != null)
        {
            Logger.Listeners.Remove(_one);
            Logger.Listeners.Add(_one._copy);
            _one = null;
        }
    }
}
