// CrowdedFires.cs - Many fires together shine weaker, and far ones fade away (REN-40). Off by default.

using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Many fires together shine weaker, and far ones fade away (REN-40; user, 2026-12-29).</summary>
internal static class CrowdedFires
{
    private const float ListSeconds = 0.5f;
    private const int PerFrame = 150;
    private const double RoundSeconds = 0.1d;
    private static readonly List<CrowdedFire> Fires = new();
    private static readonly TurnPace Pace = new(RoundSeconds, PerFrame);

    private static readonly KindWalk Burning = new("fires", thing => thing.TryGetComponent(out Fireplace _),
        thing => Fires.Add(new CrowdedFire(thing) { SeenAt = Time.time }));

    private static int _lit;
    private static int _next;
    private static float _nextList;

    internal static void Round(float now)
    {
        Camera camera = Utils.GetMainCamera();
        if (camera != null)
        {
            Burning.Round(now);
        }

        if (camera != null && now >= _nextList)
        {
            _nextList = now + ListSeconds;
            Rank(camera.transform.position);
        }

        int turns = camera == null ? 0 : Pace.Turns(Fires.Count, Time.unscaledDeltaTime);
        for (int i = 0; i < turns; i++)
        {
            _next = _next + 1 < Fires.Count ? _next + 1 : 0;
            CrowdedFire fire = Fires[_next];
            if (!fire.IsGone)
            {
                fire.Look(_lit, now - fire.SeenAt);
            }

            fire.SeenAt = now;
        }

        CrowdedFiresFeature.Fires.Counter.Count(_lit > FireCrowd.Few);
        if (RuleLog.Due("CrowdedFires.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CrowdedFires.Round", RuleLog.DetailSeconds, $"CrowdedFires.Round: {Text()}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"CrowdedFires.Forget: {Fires.Count} fire(s) are as in the game again");
        Fires.ForEach(fire => fire.Restore());
        Fires.Clear();
        Burning.Forget();
        _lit = 0;
        _next = 0;
        _nextList = 0f;
    }

    /// <summary>How many burn, and what is left of the nearest, a middle and the farthest one.</summary>
    internal static string Text()
    {
        string some = Fires.Count == 0
            ? "none"
            : $"{Fires[0].Now} / {Fires[Fires.Count / 2].Now} / {Fires[Fires.Count - 1].Now}";
        string text = $"{_lit} of {Fires.Count} burn; light, glow and flame of the nearest, a middle and the " +
                      $"farthest one: {some}; {FireParts.Text()}";
        return RuleLog.Decision("CrowdedFires.Text", text);
    }

    /// <summary>What is left of one fire, 0 is the nearest. Expected outcome: all of it when there is none.</summary>
    internal static (float Light, float Glow, float Flame) At(int rank)
    {
        return RuleLog.Decision("CrowdedFires.At", rank >= 0 && rank < Fires.Count ? Fires[rank].Now : (1f, 1f, 1f));
    }

    // nearest first; only fires that burn and can be seen at all count
    private static void Rank(Vector3 eye)
    {
        foreach (CrowdedFire gone in Fires.FindAll(fire => fire.IsGone))
        {
            gone.Restore();
        }

        Fires.RemoveAll(fire => fire.IsGone);
        Fires.ForEach(fire => fire.Measure(eye));
        Fires.Sort((one, other) => one.Metres.CompareTo(other.Metres));
        _lit = 0;
        foreach (CrowdedFire fire in Fires)
        {
            fire.Rank = _lit;
            _lit += fire.Metres < FireCrowd.Off && fire.IsLit() ? 1 : 0;
        }

        if (RuleLog.Due("CrowdedFires.Rank", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CrowdedFires.Rank", RuleLog.DetailSeconds, $"CrowdedFires.Rank: {_lit} of {Fires.Count}");
        }
    }
}
