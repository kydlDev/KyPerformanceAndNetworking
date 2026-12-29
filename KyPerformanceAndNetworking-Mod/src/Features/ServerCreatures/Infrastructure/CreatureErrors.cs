// CreatureErrors.cs - Counts the errors that creatures throw (OWN-15). It hears every line of the log, so it never
// writes one.

using System.Linq;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.ServerCreatures.Infrastructure;

/// <summary>Counts the errors that creatures throw (OWN-15).</summary>
internal static class CreatureErrors
{
    private static readonly string[] Marks = { "MonsterAI", "BaseAI", "AnimalAI", "Character", "Humanoid" };
    private static int _count;

    internal static void Begin()
    {
        Application.logMessageReceived += Heard;
    }

    internal static void End()
    {
        Application.logMessageReceived -= Heard;
    }

    /// <summary>How many there were since the last question.</summary>
    internal static int Take()
    {
        int count = _count;
        _count = 0;
        return count;
    }

    // some code of a creature may ask for the player of this PC, and a server has none
    private static void Heard(string text, string stack, LogType type)
    {
        _count += type == LogType.Exception && Marks.Any(stack.Contains) ? 1 : 0;
    }
}
