// Facing.cs - Somebody who does not move keeps looking where he looked (FIX-17).

using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

/// <summary>
///     Somebody who does not move keeps looking where he looked (FIX-17). Without a direction the engine writes a line
///     into the log, in every step, and turns him to the north.
/// </summary>
// kydl:read-only-observer - it answers with the direction somebody has already; the game does the turning.
internal static class Facing
{
    // far below any real movement, far above what the engine takes for nothing
    private const float Nothing = 1e-8f;
    private const float Hint = 0.01f;

    /// <summary>In place of the engine's own method while somebody slides over ice.</summary>
    internal static Quaternion Of(Vector3 direction, Character who)
    {
        bool stands = direction.sqrMagnitude < Nothing;
        FixesFeature.Ice.Counter.Count(stands);
        if (RuleLog.Due("Facing.Of", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Facing.Of", RuleLog.DetailSeconds, $"Facing.Of: {who.name}, stands={stands}");
        }

        return stands ? who.transform.rotation : Quaternion.LookRotation(direction);
    }

    /// <summary>Straight up or down has no side: it gets a hint of where he looks now.</summary>
    internal static Vector3 WithSide(Vector3 direction, Character who)
    {
        float length = direction.sqrMagnitude;
        float flat = direction.x * direction.x + direction.z * direction.z;
        bool straight = length > Nothing && flat < Nothing * length;
        if (RuleLog.Due("Facing.WithSide", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Facing.WithSide", RuleLog.DetailSeconds, $"Facing.WithSide: straight={straight}");
        }

        return straight ? direction + who.transform.forward * (Hint * Mathf.Sqrt(length)) : direction;
    }
}
