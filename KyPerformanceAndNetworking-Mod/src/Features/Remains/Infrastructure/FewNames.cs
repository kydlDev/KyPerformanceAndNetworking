// FewNames.cs - Only the nearest players have their name above their head (CRW-06).

// kydl:read-only-observer - it only says whose name is shown.

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Remains.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Remains.Infrastructure;

/// <summary>
///     Only the nearest players have their name above their head (CRW-06). Bosses and mounts always have it.
/// </summary>
internal static class FewNames
{
    private const float LookSeconds = 0.5f;
    private static HashSet<Character> _named = new();
    private static float _next;

    internal static bool IsNamed(Character who, bool shows)
    {
        float now = Time.time;
        if (now >= _next || now < _next - LookSeconds)
        {
            _next = now + LookSeconds;
            Look();
        }

        bool named = shows && (!who.IsPlayer() || _named.Contains(who));
        FewNamesFeature.Names.Counter.Count(shows && !named);
        return RuleLog.Decision("FewNames.IsNamed", named);
    }

    internal static void Forget()
    {
        RuleLog.Verbose($"FewNames.Forget: {_named.Count} name(s)");
        _named = new HashSet<Character>();
        _next = 0f;
    }

    private static void Look()
    {
        Vector3 here = Player.m_localPlayer == null ? Vector3.zero : Player.m_localPlayer.transform.position;
        _named = CrowdLimits.Of(Player.GetAllPlayers().Where(one => one != Player.m_localPlayer)
                .Select(one => ((Character)one, Vector3.Distance(one.transform.position, here))), CrowdLimits.Names,
            float.MaxValue);
        RuleLog.Decision("FewNames.Look", _named.Count);
    }
}
