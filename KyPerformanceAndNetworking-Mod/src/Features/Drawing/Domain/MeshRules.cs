// MeshRules.cs - On which PC may far pieces stay a mesh only? (REN-17).

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>On which PC may far pieces stay a mesh only? (REN-17).</summary>
internal static class MeshRules
{
    /// <summary>
    ///     A guest may always do it, a host only while he plays alone: others count on what stands on his PC. A server
    ///     without a screen draws nothing.
    /// </summary>
    internal static bool MayRun(bool dedicated, bool host, int guests)
    {
        return RuleLog.Decision("MeshRules.MayRun", !dedicated && (!host || guests == 0));
    }
}
