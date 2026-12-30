// SignReach.cs - From which distance on is the text of a sign not drawn? (REN-14)

using System;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     How strongly is the text of a sign drawn (REN-14)? Not at all from 55 m on, fully up to 35 m, in between it gets
///     clearer with every step towards it.
/// </summary>
internal static class SignReach
{
    internal const float Gone = 55f;
    internal const float Full = 35f;

    internal static float Strength(float distance)
    {
        float strength = Math.Max(0f, Math.Min(1f, (Gone - distance) / (Gone - Full)));
        return RuleLog.Decision("SignReach.Strength", strength);
    }
}
