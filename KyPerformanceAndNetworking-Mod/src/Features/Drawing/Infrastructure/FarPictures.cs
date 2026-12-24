// FarPictures.cs - What is left out far away: models of a point or two, and particles that are a small spot (BIO-02,
// BIO-03). kydl:read-only-observer - only asks whether an object is a creature or player, to leave it alone

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     What is left out far away (BIO-02, BIO-03): models of a point or two, and particles that are a small spot.
///     Matters most where very much lies around, such as the ruins and embers of the Ashlands and the snow of the Deep
///     North, with a large view distance. Never creatures and players.
/// </summary>
internal static class FarPictures
{
    internal static FarWalk Tiny { get; } = new("tiny things", PictureShare.Tiny, Models);

    internal static FarWalk Particles { get; } = new("particles", PictureShare.Spot, Loops);

    private static IEnumerable<FarPart> Models(ZNetView thing)
    {
        // the outer shell of a place with its own weather is shown and hidden by the game with the same switch
        var shells = new HashSet<MeshRenderer>(thing.GetComponentsInChildren<EnvZone>(true)
            .Select(zone => zone.m_exteriorMesh));
        List<FarPart> parts = thing.TryGetComponent(out Character _)
            ? new List<FarPart>()
            : thing.GetComponentsInChildren<MeshRenderer>(true)
                .Where(part => !part.forceRenderingOff && !shells.Contains(part))
                .Select(part => new FarPart(part, null)).ToList();
        if (RuleLog.Due("FarPictures.Models", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarPictures.Models", RuleLog.DetailSeconds, $"FarPictures.Models: returns {parts.Count} " +
                                                                       $"part(s)");
        }

        return parts;
    }

    // only what goes on for ever: a burst that somebody caused is over soon and may matter
    private static IEnumerable<FarPart> Loops(ZNetView thing)
    {
        List<FarPart> parts = thing.TryGetComponent(out Character _)
            ? new List<FarPart>()
            : thing.GetComponentsInChildren<ParticleSystem>(true)
                .Where(one => one.main.loop && one.TryGetComponent(out ParticleSystemRenderer _))
                .Select(one => new FarPart(one.GetComponent<ParticleSystemRenderer>(), one)).ToList();
        if (RuleLog.Due("FarPictures.Loops", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarPictures.Loops", RuleLog.DetailSeconds, $"FarPictures.Loops: returns {parts.Count} " +
                                                                      $"part(s)");
        }

        return parts;
    }
}
