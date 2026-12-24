// StatusCommand.cs - The console command "kyperf": what every feature is doing right now (FND-08).

using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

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
    public override string Help => "Shows every feature of KyPerformanceAndNetworking, its state and its work.";

    /// <inheritdoc />
    public override void Run(string[] args)
    {
        int lines = 0;
        foreach (string line in FeatureBook.Status())
        {
            global::Console.instance.Print(line);
            ModLog.Info(line);
            lines++;
        }

        ModLog.Verbose($"StatusCommand.Run: {lines} line(s), {args.Length} argument(s)");
    }
}
