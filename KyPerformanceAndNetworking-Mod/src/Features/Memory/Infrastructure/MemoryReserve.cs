// MemoryReserve.cs - A large empty block makes the program collect garbage less often (SAV-12). Off by default.

using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Memory.Infrastructure;

/// <summary>
///     A large empty block makes the program collect garbage less often (SAV-12): the more memory it has, the longer it
///     waits. Only on a PC with enough of it.
/// </summary>
internal static class MemoryReserve
{
    // a PC with 16 or 32 GB reports a little less than that
    private const int EnoughMegabytes = 15000;
    private const int PlentyMegabytes = 31000;
    private const int Small = 256 << 20;
    private const int Large = 512 << 20;
    private static byte[] _block;

    internal static void Enter()
    {
        int memory = SystemInfo.systemMemorySize;
        if (memory >= EnoughMegabytes)
        {
            _block = new byte[memory >= PlentyMegabytes ? Large : Small];
        }

        MemoryReserveFeature.Reserve.Counter.Count(_block != null);
        ModLog.Info($"Reserved {(_block?.Length ?? 0) >> Units.MegabyteBits} MB on a PC with {memory} MB.");
    }

    internal static void Forget()
    {
        ModLog.Verbose($"MemoryReserve.Forget: {(_block?.Length ?? 0) >> Units.MegabyteBits} MB");
        _block = null;
    }
}
