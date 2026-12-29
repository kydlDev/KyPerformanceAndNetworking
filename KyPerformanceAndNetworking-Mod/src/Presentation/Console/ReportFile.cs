// ReportFile.cs - Writes the last half hour into a file for a bug report (FND-08).

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Bootstrap;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Presentation.Console;

/// <summary>
///     Writes the last half hour into a file for a bug report (FND-08). It holds numbers only: no player names, no
///     addresses and nothing about the PC.
/// </summary>
internal static class ReportFile
{
    /// <summary>Expected outcome: the full path of the new file.</summary>
    internal static string Write()
    {
        DateTimeOffset now = KyClock.UtcNow.ToLocalTime();
        string game = Version.CurrentVersion.ToString();
        IEnumerable<string> lines = new[]
            {
                $"{Plugin.ModName} {Plugin.ModVersion}, {now:yyyy-MM-dd HH:mm}, game {game}",
                "", "Features"
            }
            .Concat(FeatureBook.Status())
            .Concat(new[] { "", "Connections" }).Concat(LineReport.Lines())
            .Concat(new[] { "", "Last minutes" }).Concat(FeatureBook.LastMinutes);
        string path = ModCache.File(Plugin.ModName, $"report-{now:yyyyMMdd-HHmmss}.txt");
        File.WriteAllLines(path, lines);
        ModLog.Info($"Report written: {path}");
        return path;
    }
}
