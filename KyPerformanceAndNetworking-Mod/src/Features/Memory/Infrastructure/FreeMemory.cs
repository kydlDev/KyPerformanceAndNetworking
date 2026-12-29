// FreeMemory.cs - How much memory of this PC is free (SAV-11, SAV-12).

using System;
using System.Runtime.InteropServices;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Memory.Infrastructure;

/// <summary>How much memory of this PC is free (SAV-11, SAV-12). Only Windows tells it here.</summary>
internal static class FreeMemory
{
    private const long Unknown = -1L;
    private static bool _asks = Application.platform is RuntimePlatform.WindowsPlayer or RuntimePlatform.WindowsServer;

    /// <summary>Expected outcome: megabytes, or a negative number when nobody knows.</summary>
    internal static long Megabytes()
    {
        long free = Unknown;
        try
        {
            var status = new MemoryStatus { Length = (uint)Marshal.SizeOf(typeof(MemoryStatus)) };
            if (_asks && GlobalMemoryStatusEx(ref status))
            {
                free = (long)(status.FreePhysical >> Units.MegabyteBits);
            }
        }
        catch (Exception ex)
        {
            _asks = false;
            ModLog.Warn($"FreeMemory: is not asked again - {ex.GetType().FullName}: {ex.Message}");
        }

        if (RuleLog.Due("FreeMemory", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FreeMemory", RuleLog.DetailSeconds,
                $"FreeMemory: returns {free} MB of {SystemInfo.systemMemorySize} MB");
        }

        return free;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);

    // the layout is that of Windows
    [StructLayout(LayoutKind.Sequential)]
    private record struct MemoryStatus
    {
        internal uint Length;
        internal readonly uint Load;
        internal readonly ulong TotalPhysical;
        internal readonly ulong FreePhysical;
        internal readonly ulong TotalPageFile;
        internal readonly ulong FreePageFile;
        internal readonly ulong TotalVirtual;
        internal readonly ulong FreeVirtual;
        internal readonly ulong FreeExtendedVirtual;
    }
}
