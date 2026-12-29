// CrashSigns.cs - Did the graphics driver fail in the last session, while our drawing ran? (REN-04)

using System;
using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     Did the graphics driver fail in the last session, while our drawing ran (REN-04)? A game that froze, was closed
///     by hand or ran out of memory does not count.
/// </summary>
internal static class CrashSigns
{
    private static readonly string[] Signs =
    {
        "DXGI_ERROR_DEVICE", "device removed", "device lost", "device hung", "GfxDevice was lost",
        "Failed to present D3D11 swapchain"
    };

    /// <param name="wasDrawing">Was our mark still there?</param>
    /// <param name="log">The end of the log of the last session.</param>
    internal static bool DriverFailed(bool wasDrawing, IEnumerable<string> log)
    {
        bool failed = wasDrawing && log.Any(line =>
            Signs.Any(sign => line.IndexOf(sign, StringComparison.OrdinalIgnoreCase) >= 0));
        return RuleLog.Decision("CrashSigns.DriverFailed", failed);
    }
}
