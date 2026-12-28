// RepeatedLines.cs - Was this warning or error written before? Then it is only counted. (FND-18)

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace KyPerformanceAndNetworking.Features.LogLines.Domain;

/// <summary>
///     Was this warning or error written before (FND-18)? Then it is only counted: a fault that comes 2000 times is
///     still one fault that somebody has to repair. Two lines are the same when they come from the same source with the
///     same level, the same text without its numbers, and the same method on top of the stack trace. Every other line
///     is new. It is asked by code that gets each line of the log (an ILogListener), from any thread, so it writes none
///     itself.
/// </summary>
internal sealed class RepeatedLines
{
    /// <summary>With more different lines than this everything new is written, and not kept in mind.</summary>
    internal const int MostKinds = 2000;

    private const string Trace = "\nStack trace:\n";
    private const int LongestText = 2000;
    private const int LongestShown = 160;

    // the file and the console ask about the same line, one right after the other
    [ThreadStatic] private static object _lastLine;
    [ThreadStatic] private static bool _lastAnswer;

    private readonly object _door = new();
    private readonly Dictionary<string, Kind> _kinds = new(StringComparer.Ordinal);

    /// <summary>Expected outcome: true for the first line of its kind.</summary>
    /// <param name="line">The line itself, to know it again when the next listener asks.</param>
    /// <param name="source">Who wrote it.</param>
    /// <param name="level">How bad it is, as text.</param>
    /// <param name="text">What it says.</param>
    internal bool IsNew(object line, string source, string level, string text)
    {
        if (!ReferenceEquals(line, _lastLine))
        {
            Remember(line, Note($"{level}|{source}|{KeyOf(text ?? string.Empty)}", source, level, text));
        }

        return _lastAnswer;
    }

    /// <summary>What was left out since the last call, the most frequent first.</summary>
    internal IReadOnlyList<(int Count, string Line)> TakeNews()
    {
        lock (_door)
        {
            var news = _kinds.Values.Where(kind => kind.LeftOut > 0).OrderByDescending(kind => kind.LeftOut)
                .Select(kind => (kind.LeftOut, kind.Shown)).ToList();
            foreach (Kind kind in _kinds.Values)
            {
                kind.LeftOut = 0;
            }

            return news;
        }
    }

    internal void Forget()
    {
        lock (_door)
        {
            _kinds.Clear();
        }

        Remember(null, false);
    }

    /// <summary>The text without its numbers; of a stack trace only the method on top.</summary>
    internal static string KeyOf(string text)
    {
        int trace = text.IndexOf(Trace, StringComparison.Ordinal);
        string whole = text;
        if (trace >= 0)
        {
            int from = trace + Trace.Length;
            int end = text.IndexOf('\n', from);
            string top = end < 0 ? text.Substring(from) : text.Substring(from, end - from);
            whole = $"{text.Substring(0, trace)}|{top}";
        }

        var key = new StringBuilder(Math.Min(whole.Length, LongestText));
        bool wasDigit = false;
        for (int i = 0; i < whole.Length && key.Length < LongestText; i++)
        {
            bool isDigit = char.IsDigit(whole[i]);
            if (!isDigit)
            {
                key.Append(whole[i]);
            }
            else if (!wasDigit)
            {
                key.Append('#');
            }
            else
            {
                // one sign for the whole number
            }

            wasDigit = isDigit;
        }

        return key.ToString();
    }

    private static void Remember(object line, bool answer)
    {
        _lastLine = line;
        _lastAnswer = answer;
    }

    private bool Note(string key, string source, string level, string text)
    {
        lock (_door)
        {
            bool known = _kinds.TryGetValue(key, out Kind kind);
            if (known)
            {
                kind.LeftOut++;
            }
            else if (_kinds.Count < MostKinds)
            {
                _kinds[key] = new Kind { Shown = $"[{level}: {source}] {FirstLine(text)}" };
            }
            else
            {
                // too many different ones: it is written every time
            }

            return !known;
        }
    }

    private static string FirstLine(string text)
    {
        string first = (text ?? string.Empty).Split('\n')[0].Trim();
        return first.Length <= LongestShown ? first : first.Substring(0, LongestShown) + "...";
    }

    private sealed class Kind
    {
        internal int LeftOut { get; set; }

        internal string Shown { get; set; }
    }
}
