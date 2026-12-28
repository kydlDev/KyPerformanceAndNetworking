// EqualSounds.cs - Which of many equal sounds are one too many from here? (SIM-20)

using System;
using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Ambience.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Ambience.Infrastructure;

/// <summary>
///     Which of many equal sounds are one too many from here (SIM-20)? Equal are those with the same first clip. Looked
///     at twice a second, and only for kinds of which there are more than may play.
/// </summary>
internal static class EqualSounds
{
    private const float RoundSeconds = 0.5f;

    private static readonly Dictionary<int, List<(float Distance, ZSFX Sound)>> Kinds = new();
    private static readonly HashSet<ZSFX> TooMany = new();

    private static readonly Comparison<(float Distance, ZSFX Sound)> Nearest =
        (one, other) => one.Distance.CompareTo(other.Distance);

    private static float _next;

    /// <summary>Only the nearest of many equal ones play, unless a test wants the old way.</summary>
    internal static bool On { get; set; } = true;

    internal static int Count => TooMany.Count;

    internal static bool Has(ZSFX sound)
    {
        return RuleLog.Decision("EqualSounds.Has", TooMany.Contains(sound));
    }

    /// <summary>Expected outcome: true twice a second.</summary>
    internal static bool IsDue(float now)
    {
        bool due = now >= _next;
        _next = due ? now + RoundSeconds : _next;
        return RuleLog.Decision("EqualSounds.IsDue", due);
    }

    /// <param name="all">Every sound that goes on and on.</param>
    /// <param name="ear">Where the player hears from.</param>
    internal static void Round(IEnumerable<ZSFX> all, Vector3 ear)
    {
        if (On)
        {
            Sort(all, ear);
        }
        else
        {
            TooMany.Clear();
        }

        foreach (List<(float Distance, ZSFX Sound)> kind in Kinds.Values)
        {
            Choose(kind);
            kind.Clear();
        }

        if (RuleLog.Due("EqualSounds.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EqualSounds.Round", RuleLog.DetailSeconds,
                $"EqualSounds.Round: {Kinds.Count} kind(s), {TooMany.Count} one(s) too many");
        }
    }

    internal static void Lost(ZSFX sound)
    {
        bool known = TooMany.Remove(sound);
        if (RuleLog.Due("EqualSounds.Lost", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EqualSounds.Lost", RuleLog.DetailSeconds, $"EqualSounds.Lost: known={known}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"EqualSounds.Forget: {TooMany.Count} one(s) too many");
        Kinds.Clear();
        TooMany.Clear();
        _next = 0f;
    }

    private static void Sort(IEnumerable<ZSFX> all, Vector3 ear)
    {
        int count = 0;
        foreach (ZSFX sound in all)
        {
            AudioClip clip = sound != null && sound.m_audioClips.Length > 0 ? sound.m_audioClips[0] : null;
            if (clip != null)
            {
                int kind = clip.GetInstanceID();
                if (!Kinds.TryGetValue(kind, out List<(float Distance, ZSFX Sound)> equal))
                {
                    Kinds[kind] = equal = new List<(float Distance, ZSFX Sound)>();
                }

                equal.Add((Vector3.Distance(sound.transform.position, ear), sound));
                count++;
            }
        }

        if (RuleLog.Due("EqualSounds.Sort", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EqualSounds.Sort", RuleLog.DetailSeconds, $"EqualSounds.Sort: {count} sound(s)");
        }
    }

    private static void Choose(List<(float Distance, ZSFX Sound)> kind)
    {
        if (kind.Count > HearingRules.MostEqual)
        {
            kind.Sort(Nearest);
        }

        for (int i = 0; i < kind.Count; i++)
        {
            ZSFX sound = kind[i].Sound;
            if (HearingRules.IsOneTooMany(i, TooMany.Contains(sound)))
            {
                TooMany.Add(sound);
            }
            else
            {
                TooMany.Remove(sound);
            }
        }

        if (RuleLog.Due("EqualSounds.Choose", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EqualSounds.Choose", RuleLog.DetailSeconds, $"EqualSounds.Choose: {kind.Count} equal");
        }
    }
}
