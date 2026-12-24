// StatusCommand.cs - The console command "kyperf": what every feature is doing right now (FND-08).

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Presentation.Console;

/// <summary>
///     The console command "kyperf": what every feature is doing right now (FND-08). Like every command of these mods
///     it exists only where KydlTools is loaded.
/// </summary>
internal sealed class StatusCommand : KyCommand
{
    /// <inheritdoc />
    public override string Name => "kyperf";

    /// <inheritdoc />
    public override string Help => "Shows every feature of KyPerformanceAndNetworking, its state and its work. " +
                                   "kyperf report: writes all of it with the last half hour into a file.";

    /// <inheritdoc />
    public override void Run(string[] args)
    {
        int lines = 0;
        bool report = args.Any(word => word.Equals("report", StringComparison.OrdinalIgnoreCase));
        IEnumerable<string> text = report
            ? new[] { $"Written: {ReportFile.Write()}" }
            : FeatureBook.Status().Concat(LineReport.Lines());
        foreach (string line in text)
        {
            global::Console.instance.Print(line);
            ModLog.Info(line);
            lines++;
        }

        ModLog.Verbose($"StatusCommand.Run: {lines} line(s), {args.Length} argument(s)");
    }
}
