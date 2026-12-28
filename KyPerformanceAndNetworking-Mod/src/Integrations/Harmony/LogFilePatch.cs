// LogFilePatch.cs - A line that was written before is not written into the file again (FND-18).

using BepInEx.Logging;
using HarmonyLib;
using KyPerformanceAndNetworking.Features.LogLines.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     A line that was written before is not written into the file LogOutput.log again (FND-18). This stands in front
///     of an ILogListener: a line written from here would come back to it, so it writes none.
/// </summary>
[HarmonyPatch(typeof(DiskLogListener), nameof(DiskLogListener.LogEvent))]
internal static class LogFilePatch
{
    internal static bool Prefix(LogEventArgs eventArgs)
    {
        return RepeatedLog.IsWritten(eventArgs);
    }
}
