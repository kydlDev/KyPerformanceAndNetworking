// LampChecks.cs - A lamp asks how far away the player is only when he went far enough (FND-17).

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Ambience.Infrastructure;

/// <summary>
///     A lamp asks how far away the player is only when he went far enough to change the answer (FND-17). In the game
///     each lamp asks every second. Here the loop of the game runs for a moment when something changes, so a lamp fades
///     in and out as before. While a setting limits the number of lamps, the game does it.
/// </summary>
internal static class LampChecks
{
    private const string Loop = "UpdateLoop";

    // longer than any fade of the game
    private const float RunSeconds = 3f;
    private const float Teleport = 30f;
    private const float AnyWay = float.MaxValue / 4f;
    private static readonly TravelQueue<LightLod> Waiting = new();
    private static readonly Dictionary<LightLod, float> Running = new();

    private static readonly AccessTools.FieldRef<HashSet<LightLod>> All =
        AccessTools.StaticFieldRefAccess<HashSet<LightLod>>(AccessTools.Field(typeof(LightLod), "m_lights"));

    private static Vector3 _last;
    private static bool _works;

    internal static string Text => $"{Waiting.Count} lamp(s) wait, {Running.Count} change";

    /// <summary>A lamp is switched on. Expected outcome: true when we look after it.</summary>
    internal static bool Takes(LightLod lamp)
    {
        if (_works)
        {
            Run(lamp);
        }

        return RuleLog.Decision("LampChecks.Takes", _works);
    }

    internal static void Round(float now)
    {
        Player player = Player.m_localPlayer;
        bool works = player != null && LightLod.m_lightLimit < 0 && LightLod.m_shadowLimit < 0 &&
                     !GameCamera.InFreeFly();
        if (works != _works)
        {
            Change(works);
        }

        if (works)
        {
            Go(player.transform.position);
            foreach (LightLod lamp in Running.Where(one => now >= one.Value).Select(one => one.Key).ToList())
            {
                Rest(lamp);
            }
        }

        LampChecksFeature.Lamps.Counter.Count(Running.Count > 0);
        if (RuleLog.Due("LampChecks.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LampChecks.Round", RuleLog.DetailSeconds, $"LampChecks.Round: works={works}, {Text}");
        }
    }

    /// <summary>Every lamp asks by itself again.</summary>
    internal static void Forget()
    {
        ModLog.Verbose($"LampChecks.Forget: {Text}");
        Change(false);
    }

    private static void Go(Vector3 place)
    {
        float metres = Vector3.Distance(place, _last);
        _last = place;
        List<LightLod> due = Waiting.Go(metres);
        if (metres > Teleport)
        {
            due.AddRange(Waiting.Go(AnyWay));
        }

        foreach (LightLod lamp in due.Where(one => one != null && one.isActiveAndEnabled))
        {
            Run(lamp);
        }

        RuleLog.Decision("LampChecks.Go", due.Count);
    }

    private static void Change(bool works)
    {
        _works = works;
        Waiting.Clear();
        Running.Clear();
        foreach (LightLod lamp in All().Where(one => one != null && one.isActiveAndEnabled).ToList())
        {
            lamp.StopCoroutine(Loop);
            if (works)
            {
                Run(lamp);
            }
            else
            {
                lamp.StartCoroutine(Loop);
            }
        }

        RuleLog.Verbose($"LampChecks.Change: works={works}");
    }

    private static void Run(LightLod lamp)
    {
        if (!Running.ContainsKey(lamp))
        {
            lamp.StartCoroutine(Loop);
        }

        Running[lamp] = Time.time + RunSeconds;
        RuleLog.Decision("LampChecks.Run", Running.Count);
    }

    // the way to the nearer one of its two borders; lamps that somebody carries are asked again after a metre
    private static void Rest(LightLod lamp)
    {
        Running.Remove(lamp);
        if (lamp != null && lamp.isActiveAndEnabled)
        {
            lamp.StopCoroutine(Loop);
            float metres = Vector3.Distance(lamp.transform.position, _last);
            float way = Mathf.Min(Mathf.Abs(metres - lamp.m_lightDistance), Mathf.Abs(metres - lamp.m_shadowDistance));
            Waiting.Add(lamp, lamp.GetComponentInParent<Rigidbody>() != null ? 1d : way);
        }

        RuleLog.Decision("LampChecks.Rest", Waiting.Count);
    }
}
