// KeptBlocks.cs - Joined blocks of buildings stay on the disk for the next visit (REN-15).

using System.IO;
using BepInEx;
using KydlCore.Common;
using KyPerformanceAndNetworking.Bootstrap;
using KyPerformanceAndNetworking.Features.Foundation.Execution;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Joined blocks of buildings stay on the disk for the next visit (REN-15). Whether that is faster than joining
///     them again depends on the disk and the processor, so both times are measured and told in the log.
/// </summary>
internal static class KeptBlocks
{
    private const long Most = 1024L * 1024L * 1024L;
    private static DiskStore _store;

    internal static void Begin()
    {
        End();
        _store = new DiskStore(Path.Combine(Paths.CachePath, Plugin.ModName, "blocks"), Most,
            () => KyClock.UtcNow.UtcDateTime);
        JoinWork.Store = _store;
        ModLog.Verbose($"KeptBlocks.Begin: at most {Most} bytes");
    }

    internal static void End()
    {
        JoinWork.Store = null;
        _store?.Dispose();
        _store = null;
        ModLog.Verbose($"KeptBlocks.End: {Text()}");
    }

    /// <summary>The world was left: both times go into the log.</summary>
    internal static void Forget()
    {
        ModLog.Info($"Blocks of buildings: {Text()}");
    }

    private static string Text()
    {
        (int made, double madeMs) = JoinWork.Times.Made;
        (int read, double readMs) = JoinWork.Times.Read;
        return RuleLog.Decision("KeptBlocks.Text", $"{made} joined in {madeMs:0.0} ms each, {read} read from the " +
                                                   $"disk in {readMs:0.0} ms each");
    }
}
