// QueuedLog.cs - The file of the log is written by another core (FND-14). An ILogListener never writes a line itself.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using BepInEx.Logging;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.LogLines.Domain;
using UnityEngine;
using Logger = BepInEx.Logging.Logger;

namespace KyPerformanceAndNetworking.Features.LogLines.Infrastructure;

/// <summary>
///     The file of the log is written by another core (FND-14). It stands in the place of the loader's own writer and
///     uses its file. Warnings and errors are written at once, together with everything that waited before them; other
///     lines every two seconds. After a crash the last two seconds of ordinary lines can be missing.
/// </summary>
internal sealed class QueuedLog : ILogListener
{
    private const int PauseMs = 2000;
    private const LogLevel Faults = LogLevel.Fatal | LogLevel.Error | LogLevel.Warning;
    private static QueuedLog _one;
    private readonly DiskLogListener _file;
    private readonly LineQueue _lines = new();
    private readonly AutoResetEvent _wake = new(false);
    private readonly object _writing = new();
    private volatile bool _ends;
    private string _fault;
    private int _lost;

    private QueuedLog(DiskLogListener file)
    {
        _file = file;
        new Thread(Loop) { IsBackground = true, Name = "KyPAN log" }.Start();
    }

    /// <summary>Lines that another core wrote.</summary>
    internal static long Written { get; private set; }

    public void LogEvent(object sender, LogEventArgs eventArgs)
    {
        bool wanted = (eventArgs.Level & _file.DisplayedLogLevel) != LogLevel.None &&
                      (_file.WriteFromUnityLog || eventArgs.Source is not UnityLogSource);
        if (wanted && (!LifecycleRules.IsAttached(LogLinesFeature.Repeated.State) || RepeatedLog.IsWritten(eventArgs)))
        {
            _lines.Add(eventArgs.ToString());
            if ((eventArgs.Level & Faults) != LogLevel.None)
            {
                WriteAll();
            }
        }
    }

    public void Dispose()
    {
        _ends = true;
        _wake.Set();
        WriteAll();
    }

    internal static void Begin()
    {
        DiskLogListener file = Logger.Listeners.OfType<DiskLogListener>().FirstOrDefault();
        if (_one == null && file != null)
        {
            _one = new QueuedLog(file);
            Logger.Listeners.Add(_one);
            Logger.Listeners.Remove(file);
            Application.quitting += End;
        }
    }

    internal static void End()
    {
        if (_one != null)
        {
            Application.quitting -= End;
            Logger.Listeners.Remove(_one);
            _one.Dispose();
            Logger.Listeners.Add(_one._file);
            _one = null;
        }
    }

    private void Loop()
    {
        while (!_ends)
        {
            _wake.WaitOne(PauseMs);
            WriteAll();
        }
    }

    private void WriteAll()
    {
        lock (_writing)
        {
            List<string> lines = _lines.Take();
            try
            {
                WriteFault();
                lines.ForEach(_file.LogWriter.WriteLine);
                _file.LogWriter.Flush();
                Written += lines.Count;
            }
            catch (Exception e)
            {
                // the disk is full or the file is closed: the game goes on, and the next line that can be written tells
                // it
                _fault = $"{e.GetType().FullName}: {e.Message}";
                _lost += lines.Count;
            }
        }
    }

    private void WriteFault()
    {
        if (_fault != null)
        {
            _file.LogWriter.WriteLine($"[Warning:KyPerformanceAndNetworking] {_lost} line(s) not written: {_fault}");
            _fault = null;
            _lost = 0;
        }
    }
}
