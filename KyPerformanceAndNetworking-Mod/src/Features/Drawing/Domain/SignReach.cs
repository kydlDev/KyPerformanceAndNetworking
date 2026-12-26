// SignReach.cs - From which distance on is the text of a sign not drawn? (REN-14)

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     From which distance on is the text of a sign not drawn (REN-14)? Two values, so that nothing blinks.
/// </summary>
internal static class SignReach
{
    internal const float Goes = 45f;
    internal const float Comes = 40f;

    internal static bool MayGo(bool isGone, float distance)
    {
        return RuleLog.Decision("SignReach.MayGo", distance > (isGone ? Comes : Goes));
    }
}
