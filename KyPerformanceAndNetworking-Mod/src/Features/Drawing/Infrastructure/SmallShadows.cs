// SmallShadows.cs - Small things far away cast no shadow (REN-07).

// kydl:read-only-observer - it switches shadows of things; creatures are looked at only to leave them out.

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Small things far away cast no shadow (REN-07): dropped items, crops, berries, small stones, graves. The engine
///     looks at each of them again for every shadow picture, although the shadow is a few points large. Never
///     buildings, creatures and anything of two metres or more.
/// </summary>
internal static class SmallShadows
{
    /// <summary>Without a shadow from this distance on; the governor makes it shorter.</summary>
    internal const float Usual = 60f;

    private const float Back = 5f;
    private const float Small = 2f;
    private const float ListSeconds = 3f;
    private const int PerFrame = 80;
    private const double RoundSeconds = 1.5d;

    private static readonly AccessTools.FieldRef<ZNetScene, Dictionary<ZDO, ZNetView>> All =
        AccessTools.FieldRefAccess<ZNetScene, Dictionary<ZDO, ZNetView>>("m_instances");

    private static readonly List<ZNetView> Things = new();
    private static readonly Dictionary<ZNetView, List<(Renderer Part, ShadowCastingMode Mode)>> Off = new();
    private static readonly Dictionary<int, bool> Kinds = new();
    private static readonly TurnPace Pace = new(RoundSeconds, PerFrame);
    private static float _nextList;
    private static int _next;

    internal static float Reach { get; set; } = Usual;

    internal static void Round(float now)
    {
        Camera camera = Utils.GetMainCamera();
        if (camera != null && now >= _nextList)
        {
            _nextList = now + ListSeconds;
            Things.Clear();
            Things.AddRange(All(ZNetScene.instance).Values.Where(IsSmall));
            foreach (ZNetView gone in Off.Keys.Where(thing => thing == null).ToList())
            {
                Off.Remove(gone);
            }
        }

        int turns = Pace.Turns(Things.Count, Time.unscaledDeltaTime);
        for (int i = 0; camera != null && i < turns; i++)
        {
            _next = _next + 1 < Things.Count ? _next + 1 : 0;
            Look(Things[_next], camera.transform.position);
        }

        DrawingFeature.Small.Counter.Count(Off.Count > 0);
        if (RuleLog.Due("SmallShadows.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SmallShadows.Round", RuleLog.DetailSeconds, $"SmallShadows.Round: {Things.Count} small " +
                                                                       $"thing(s), {Off.Count} without a shadow");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"SmallShadows.Forget: {Off.Count} get their shadow back");
        foreach (ZNetView thing in Off.Keys.ToList())
        {
            GiveBack(thing);
        }

        Off.Clear();
        Things.Clear();
        Kinds.Clear();
        _nextList = 0f;
    }

    private static void Look(ZNetView thing, Vector3 eye)
    {
        bool here = thing != null;
        bool off = here && Off.ContainsKey(thing);
        float distance = here ? Vector3.Distance(thing.transform.position, eye) : 0f;
        if (here && !off && distance > Reach)
        {
            var parts = new List<(Renderer, ShadowCastingMode)>();
            foreach (Renderer part in thing.GetComponentsInChildren<Renderer>())
            {
                if (part.shadowCastingMode is ShadowCastingMode.On or ShadowCastingMode.TwoSided)
                {
                    parts.Add((part, part.shadowCastingMode));
                    part.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            Off[thing] = parts;
        }
        else if (off && distance < Reach - Back)
        {
            GiveBack(thing);
            Off.Remove(thing);
        }
        else
        {
            // as it should be
        }

        if (RuleLog.Due("SmallShadows.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SmallShadows.Look", RuleLog.DetailSeconds, $"SmallShadows.Look: here={here}, at " +
                                                                      $"{distance:0}m, was off={off}");
        }
    }

    private static void GiveBack(ZNetView thing)
    {
        foreach ((Renderer part, ShadowCastingMode mode) in Off[thing])
        {
            if (part != null)
            {
                part.shadowCastingMode = mode;
            }
        }

        if (RuleLog.Due("SmallShadows.GiveBack", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SmallShadows.GiveBack", RuleLog.DetailSeconds, $"SmallShadows.GiveBack: " +
                                                                          $"{Off[thing].Count} part(s)");
        }
    }

    // the size of the first one of a kind counts for all
    private static bool IsSmall(ZNetView thing)
    {
        int kind = thing == null || !thing.IsValid() ? 0 : thing.GetZDO().GetPrefab();
        bool small = false;
        if (kind != 0 && !Kinds.TryGetValue(kind, out small))
        {
            Renderer[] parts = thing.GetComponentsInChildren<Renderer>();
            small = parts.Length > 0 && thing.GetComponent<Piece>() == null &&
                    thing.GetComponent<Character>() == null && thing.GetComponent<Projectile>() == null &&
                    thing.GetComponent<Ragdoll>() == null &&
                    parts.All(part => part.bounds.size.magnitude < Small);
            Kinds[kind] = small;
        }

        if (RuleLog.Due("SmallShadows.IsSmall", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SmallShadows.IsSmall", RuleLog.DetailSeconds, $"SmallShadows.IsSmall: kind {kind}, " +
                                                                         $"returns {small}");
        }

        return small;
    }
}
