// LogConsolePatch.cs - A line that was written before is not written into the console again (FND-18).

using BepInEx.Logging;
using HarmonyLib;
using KyPerformanceAndNetworking.Features.LogLines.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     A line that was written before is not written into the console again (FND-18). This stands in front of an
///     ILogListener: a line written from here would come back to it, so it writes none.
/// </summary>
[HarmonyPatch(typeof(ConsoleLogListener), nameof(ConsoleLogListener.LogEvent))]
internal static class LogConsolePatch
{
    internal static bool Prefix(LogEventArgs eventArgs)
    {
        return RepeatedLog.IsWritten(eventArgs);
    }
}
