// PortalColours.cs - A portal whose colour is settled does not set it in every frame (SIM-39).

using KyPerformanceAndNetworking.Features.Ambience.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Ambience.Infrastructure;

/// <summary>
///     A portal whose colour is settled does not set it in every frame (SIM-39). It fades for a second when the other
///     side appears or goes; the rest of the time the game writes the same colour into its material.
/// </summary>
internal static class PortalColours
{
    /// <summary>Must this portal set its colour in this frame?</summary>
    internal static bool Must(Object portal, bool connected, float faded)
    {
        bool must = PortalTurns.Must(portal.GetInstanceID(), connected, faded, Time.frameCount);
        AmbienceFeature.Portals.Counter.Count(must);
        return RuleLog.Decision("PortalColours.Must", must);
    }
}
