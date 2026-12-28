// OpenFires.cs - Can the smoke of this fire gather anywhere? (SIM-28, OPT-06)

using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Gameplay.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Ambience.Infrastructure;

/// <summary>
///     Can the smoke of this fire gather anywhere (SIM-28, OPT-06)? Under a roof or between walls it puts fires out and
///     hurts, and a spreading fire ends by its own smoke, also in the open. Everywhere else smoke is only a picture.
/// </summary>
internal static class OpenFires
{
    private const float CoverSeconds = 10f;
    private const int MostFires = 5000;
    private const float SmokeReach = 10f;
    private static readonly Dictionary<int, (bool Open, float Until)> Fires = new();

    /// <summary>Expected outcome: true when its smoke is only a picture.</summary>
    internal static bool IsHarmless(SmokeSpawner fire, float now)
    {
        int id = fire.GetInstanceID();
        if (!Fires.TryGetValue(id, out (bool Open, float Until) state) || now >= state.Until)
        {
            Cover.GetCoverForPoint(fire.transform.position, out float cover, out bool underRoof);
            state = (Fewer.IsOpen(underRoof, cover), now + CoverSeconds);
            if (Fires.Count >= MostFires)
            {
                Fires.Clear();
            }

            Fires[id] = state;
        }

        return RuleLog.Decision("OpenFires.IsHarmless", state.Open && !Spreads(fire));
    }

    internal static void Forget()
    {
        ModLog.Verbose($"OpenFires.Forget: {Fires.Count} fire(s)");
        Fires.Clear();
    }

    // spreading fires look for smoke right around them, whoever it is from
    private static bool Spreads(SmokeSpawner fire)
    {
        bool result = Fire.s_fires.Exists(one => one != null &&
                                                 Vector3.Distance(one.transform.position, fire.transform.position) <
                                                 SmokeReach);
        return RuleLog.Decision("OpenFires.Spreads", result);
    }
}
