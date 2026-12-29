// FightPoses.cs - Far figures that fight are drawn from ready poses as well (CRW-03).

// kydl:read-only-observer - only the picture is another one; blows, damage and death stay as in the game.

using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Figures.Infrastructure;

/// <summary>
///     Far figures that fight are drawn from ready poses as well (CRW-03): blows, stumbling and falling. The engine
///     goes on with the state of the movement when nobody sees it, and that says which pose comes next.
/// </summary>
internal static class FightPoses
{
    /// <summary>Has its own switch: CRW-03b.</summary>
    internal static bool IsOn { get; private set; }

    internal static void Switch(bool on)
    {
        RuleLog.Verbose($"FightPoses.Switch: {on}");
        IsOn = on;
        ReadyFigures.Forget();
    }

    /// <summary>The number of the movement in a fight; 0 while it only stands, walks or runs.</summary>
    internal static int StateOf(Character one, Animator body)
    {
        bool fights = one.InAttack() || one.IsStaggering() || one.IsDead();
        bool goesOn = body != null && body.isActiveAndEnabled && body.cullingMode != AnimatorCullingMode.CullCompletely;
        return RuleLog.Decision("FightPoses.StateOf",
            fights && goesOn ? body.GetCurrentAnimatorStateInfo(0).fullPathHash : 0);
    }
}
