// MemoryTestHooks.cs - the DrakesTestLab hook that changes how garbage is collected while the game runs.

using System;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Memory.Infrastructure;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hook that changes how garbage is collected while the game runs, so one game compares all values
///     (SAV-12).
/// </summary>
internal static class MemoryTestHooks
{
    /// So much more memory in normal play (0 leaves it to the game, -1 is the usual value), and so many milliseconds
    /// for a part (0 is the usual value). Returns the memory in use and the collections so far.
    [TestHook("KyPerformanceAndNetworking.garbage")]
    private static string Tune(int megabytes, int milliseconds)
    {
        Garbage.Tune(megabytes < 0 ? Garbage.PlayMegabytes : megabytes,
            milliseconds <= 0 ? Garbage.PartMilliseconds : milliseconds);
        string text = $"{GC.GetTotalMemory(false) >> 20} MB in use, {GC.CollectionCount(0)} collection(s)";
        ModLog.Info($"MemoryTestHooks.Tune: {megabytes} MB, {milliseconds} ms, returns {text}");
        return text;
    }
}
