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
    private const float TinyMetres = 40f;

    // a part of this size is still more than a point and a half of the picture at 500 metres
    private const float Small = 0.9f;

    internal static FarWalk Tiny { get; } = new("tiny things", PictureShare.Tiny, TinyMetres, HasSmall, Models);

    internal static FarWalk Particles { get; } = new("particles", PictureShare.Spot, 0f, HasLoops, Loops);

    /// <summary>One frame for the tiny things. Counts as work while something is left out.</summary>
    internal static void TinyRound(float now)
    {
        Tiny.Round(now);
        SceneryUnits.TinyFar.Counter.Count(Tiny.Gone > 0);
        if (RuleLog.Due("FarPictures.TinyRound", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarPictures.TinyRound", RuleLog.DetailSeconds, $"FarPictures.TinyRound: {Tiny.Gone}");
        }
    }

    /// <summary>One frame for the particles. Counts as work while something is left out.</summary>
    internal static void ParticlesRound(float now)
    {
        Particles.Round(now);
        SceneryUnits.ParticlesFar.Counter.Count(Particles.Gone > 0);
        if (RuleLog.Due("FarPictures.ParticlesRound", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarPictures.ParticlesRound", RuleLog.DetailSeconds,
                $"FarPictures.ParticlesRound: {Particles.Gone}");
        }
    }

    private static bool HasSmall(ZNetView thing)
    {
        bool result = IsFilledLater(thing) || thing.GetComponentsInChildren<MeshRenderer>(true)
            .Any(part => Mathf.Max(part.bounds.size.x, part.bounds.size.y, part.bounds.size.z) < Small);
        return RuleLog.Decision("FarPictures.HasSmall", result);
    }

    private static bool HasLoops(ZNetView thing)
    {
        bool result = IsFilledLater(thing) ||
                      thing.GetComponentsInChildren<ParticleSystem>(true).Any(one => one.main.loop);
        return RuleLog.Decision("FarPictures.HasLoops", result);
    }

    // ruins and dungeons get their parts after they appeared
    private static bool IsFilledLater(ZNetView thing)
    {
        return RuleLog.Decision("FarPictures.IsFilledLater", thing.TryGetComponent(out LocationProxy _) ||
                                                             thing.TryGetComponent(out DungeonGenerator _));
    }

    private static IEnumerable<FarPart> Models(ZNetView thing)
    {
        // the outer shell of a place with its own weather is shown and hidden by the game with the same switch
        var shells = new HashSet<MeshRenderer>(thing.GetComponentsInChildren<EnvZone>(true)
            .Select(zone => zone.m_exteriorMesh));
        List<FarPart> parts = thing.TryGetComponent(out Character _)
            ? new List<FarPart>()
            : thing.GetComponentsInChildren<MeshRenderer>(true)
                .Where(part => (!part.forceRenderingOff || HideBook.IsOurs(part)) && !shells.Contains(part))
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
        List<ParticleSystem> loops = thing.TryGetComponent(out Character _)
            ? new List<ParticleSystem>()
            : thing.GetComponentsInChildren<ParticleSystem>(true)
                .Where(one => one.main.loop && one.TryGetComponent(out ParticleSystemRenderer _)).ToList();

        // the largest flame of a fire and its glow stay, the rest are extras
        bool fire = thing.TryGetComponent(out Piece _);
        ParticleSystem main = loops.Where(one => one.gameObject.activeSelf && !FarPart.IsGlow(one))
            .OrderByDescending(FarPart.Grain).FirstOrDefault();
        var parts = loops.Select(one => new FarPart(one.GetComponent<ParticleSystemRenderer>(), one,
            fire && one != main && !FarPart.IsGlow(one) ? FarPart.Grain(one) : 0f)).ToList();
        if (RuleLog.Due("FarPictures.Loops", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarPictures.Loops", RuleLog.DetailSeconds, $"FarPictures.Loops: returns {parts.Count} " +
                                                                      $"part(s)");
        }

        return parts;
    }
}
