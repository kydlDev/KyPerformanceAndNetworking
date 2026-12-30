// UnityWarnings.cs - counts Unity's warnings about short-lived memory that lives too long. A listener never logs.

using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>Counts Unity's warnings about short-lived memory that lives too long. A listener never logs.</summary>
internal static class UnityWarnings
{
    internal static int Count { get; private set; }

    internal static void Begin()
    {
        Count = 0;
        Application.logMessageReceived -= Hear;
        Application.logMessageReceived += Hear;
    }

    private static void Hear(string text, string trace, LogType kind)
    {
        if (text.Contains("JobTempAlloc") || text.Contains("older than its permitted lifetime"))
        {
            Count++;
        }
    }
}
