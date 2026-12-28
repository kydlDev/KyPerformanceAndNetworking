// ShadowStepRules.cs - Which detail step of a piece throws the shadow of its block? (REN-02)

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     Which detail step of a piece throws the shadow of its block (REN-02)? A stone wall has 420 triangles near by and
///     12 far away; its shadow is the same edge on the ground. In a castle of 25,000 pieces two of three triangles in a
///     frame were only there for shadows (2026-12-28).
/// </summary>
internal static class ShadowStepRules
{
    /// <summary>Expected outcome: the simplest step that throws a shadow; the drawn one when there is none.</summary>
    /// <param name="drawn">The step that is drawn, the finest is 0.</param>
    /// <param name="casts">For each step: does everything in it throw a plain shadow?</param>
    internal static int Of(int drawn, bool[] casts)
    {
        int result = drawn;
        for (int i = casts.Length - 1; result == drawn && i > drawn && casts[drawn]; i--)
        {
            result = casts[i] ? i : drawn;
        }

        return RuleLog.Decision("ShadowStepRules.Of", result);
    }
}
