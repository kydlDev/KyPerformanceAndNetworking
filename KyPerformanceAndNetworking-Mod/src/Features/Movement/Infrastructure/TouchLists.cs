// TouchLists.cs - The engine uses one object again and again to tell that two bodies touch (SIM-15b).

using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Movement.Infrastructure;

/// <summary>
///     The engine uses one object again and again to tell that two bodies touch (SIM-15b), instead of a new one for
///     each touch. The game reads it only while it is told.
/// </summary>
internal static class TouchLists
{
    private static bool _before;
    private static bool _ours;

    internal static void Begin()
    {
        _before = Physics.reuseCollisionCallbacks;
        _ours = true;
        Physics.reuseCollisionCallbacks = true;
        ModLog.Verbose($"TouchLists.Begin: was {_before}");
    }

    /// <summary>The value from before counts again; also called when it never began.</summary>
    internal static void End()
    {
        if (_ours)
        {
            Physics.reuseCollisionCallbacks = _before;
            _ours = false;
        }

        ModLog.Verbose($"TouchLists.End: is {Physics.reuseCollisionCallbacks}");
    }
}
