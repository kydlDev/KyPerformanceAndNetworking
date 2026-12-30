// PartTestHooks.cs - DrakesTestLab hooks for single parts of the mod: on or off, and whether they do no harm.

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>DrakesTestLab hooks for single parts of the mod: on or off, and whether they do no harm.</summary>
internal static class PartTestHooks
{
    private const float Percent = 100f;
    private const int PerTriangle = 3;
    private const int Corners = 8;

    private static readonly AccessTools.FieldRef<ZSFX, bool> TurnedDown =
        AccessTools.FieldRefAccess<ZSFX, bool>("m_disabledFromConcurrency");

    private static float _lost;
    private static float _outline;
    private static float _saved;
    private static int _goneBefore;

    /// Switches one part of the mod, or "all". Returns which ones are on now.
    [TestHook("KyPerformanceAndNetworking.part")]
    private static string Part(string name, bool on)
    {
        return NewParts.Switch(name, on) ? NewParts.Text() : $"no part {name}";
    }

    /// Which parts are on now.
    [TestHook("KyPerformanceAndNetworking.parts")]
    private static string Parts()
    {
        return NewParts.Text();
    }

    /// Compares the shadow of every wall, floor, beam and roof here: of the simple models, and of the drawn ones as it
    /// was before. shadowNumber has the results as numbers. Returns the text.
    [TestHook("KyPerformanceAndNetworking.shadowsCompared")]
    private static string ShadowsCompared(float distance)
    {
        bool before = ShadowSteps.Simple;
        float tangent = Mathf.Tan(Utils.GetMainCamera().fieldOfView * 0.5f * Mathf.Deg2Rad);
        var pieces = WearNTear.GetAllInstances().Where(PieceKinds.IsPlain).ToList();
        var told = pieces.Select(piece => (piece.name, Fine: ShadowOf(piece, tangent, distance, false),
            Simple: ShadowOf(piece, tangent, distance, true))).Where(one => one.Fine.Triangles > 0).ToList();
        ShadowSteps.Simple = before;
        foreach (IGrouping<string, (string Name, float Away)> kind in told
                     .Select(one => (one.name, Away: Away(one.Fine.Outline, one.Simple.Outline)))
                     .GroupBy(one => one.name).OrderByDescending(kind => kind.Max(one => one.Away)).Take(PerTriangle))
        {
            ModLog.Info($"PartTestHooks.Shadows: {kind.Key}, outline {kind.Max(one => one.Away):0.00} m away");
        }

        _lost = told.Count(one => one.Simple.Triangles == 0);
        _outline = told.Select(one => Away(one.Fine.Outline, one.Simple.Outline)).DefaultIfEmpty(0f).Max();
        float fine = told.Sum(one => (float)one.Fine.Triangles);
        _saved = fine > 0f ? Percent * (1f - told.Sum(one => (float)one.Simple.Triangles) / fine) : 0f;
        string text = $"{told.Count} of {pieces.Count} pieces throw a shadow, {_lost:0} of them lost it, outline at " +
                      $"most {_outline:0.00} m away, {_saved:0} % fewer triangles, at {distance:0} m";
        ModLog.Info($"PartTestHooks.ShadowsCompared: {text}");
        return text;
    }

    /// A number of the last comparison: lost (pieces), outline (metres) or saved (percent of the triangles).
    [TestHook("KyPerformanceAndNetworking.shadowNumber")]
    private static float ShadowNumber(string what)
    {
        return what switch
        {
            "lost" => _lost,
            "outline" => _outline,
            "saved" => _saved,
            _ => float.NaN
        };
    }

    /// How many far particles are left out now, in percent of what "remember" kept; "remember" returns the number.
    [TestHook("KyPerformanceAndNetworking.farPartsGone")]
    private static int FarPartsGone(string what)
    {
        int gone = FarPictures.Particles.Gone;
        _goneBefore = what == "remember" ? gone : _goneBefore;
        int result = what == "percent" ? Mathf.RoundToInt(gone * Percent / Mathf.Max(1, _goneBefore)) : gone;
        ModLog.Info($"PartTestHooks.FarPartsGone: {what}, {gone} now, {_goneBefore} before, returns {result}");
        return result;
    }

    /// Do the nearest sounds of this kind play, as far as the game wants to hear them? It allows only a few of some
    /// kinds.
    [TestHook("KyPerformanceAndNetworking.nearestPlay")]
    private static bool NearestPlay(string prefab, int count)
    {
        Vector3 ear = AudioMan.instance.GetActiveAudioListener().transform.position;
        var near = Object.FindObjectsByType<ZSFX>(FindObjectsSortMode.None)
            .Where(one => one.IsLooping() && one.transform.root.name.StartsWith(prefab))
            .OrderBy(one => Vector3.Distance(one.transform.position, ear)).Take(count).ToList();
        var wanted = near.Where(one => !TurnedDown(one)).ToList();
        int play = wanted.Count(one => one.IsPlaying());
        ModLog.Info($"PartTestHooks.NearestPlay: {play} of {wanted.Count} that the game wants, of the nearest " +
                    $"{near.Count} {prefab}");
        return near.Count == count && play > 0 && play == wanted.Count;
    }

    /// How high the player stands above the ground, in metres.
    [TestHook("KyPerformanceAndNetworking.aboveGround")]
    private static float AboveGround()
    {
        Vector3 at = Player.m_localPlayer.transform.position;
        return at.y - ZoneSystem.instance.GetGroundHeight(at);
    }

    private static (int Triangles, Bounds Outline) ShadowOf(WearNTear piece, float tangent, float distance, bool simple)
    {
        ShadowSteps.Simple = simple;
        int triangles = 0;
        var outline = new Bounds();
        IEnumerable<PieceParts.Part> parts = PieceParts.Of(piece, tangent, distance, null) ??
                                             Enumerable.Empty<PieceParts.Part>();
        foreach (PieceParts.Part part in parts.Where(part => part.Shades))
        {
            Bounds bounds = InWorld(part.Mesh.bounds, part.At);
            if (triangles == 0)
            {
                outline = bounds;
            }

            outline.Encapsulate(bounds);
            triangles += Enumerable.Range(0, part.Mesh.subMeshCount).Sum(i => (int)part.Mesh.GetIndexCount(i)) /
                         PerTriangle;
        }

        return (triangles, outline);
    }

    private static Bounds InWorld(Bounds bounds, Matrix4x4 at)
    {
        var result = new Bounds(at.MultiplyPoint3x4(bounds.center), Vector3.zero);
        for (int i = 0; i < Corners; i++)
        {
            var side = new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
            result.Encapsulate(at.MultiplyPoint3x4(bounds.center + Vector3.Scale(bounds.extents, side)));
        }

        return result;
    }

    private static float Away(Bounds one, Bounds other)
    {
        Vector3 low = one.min - other.min, high = one.max - other.max;
        return Mathf.Max(Mathf.Abs(low.x), Mathf.Abs(low.y), Mathf.Abs(low.z), Mathf.Abs(high.x), Mathf.Abs(high.y),
            Mathf.Abs(high.z));
    }
}
