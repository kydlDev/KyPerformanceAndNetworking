// FloatingTexts.cs - Damage numbers that have faded go at once, and there is a limit for far ones (SIM-23).

using System;
using System.Collections;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KyPerformanceAndNetworking.Features.Ambience.Infrastructure;

/// <summary>
///     Damage numbers that have faded go at once, and there is a limit for far ones (SIM-23). The game removes one per
///     frame, so in a large fight hundreds of invisible texts are moved around.
/// </summary>
internal static class FloatingTexts
{
    /// <summary>With so many on the screen nobody can read another far one.</summary>
    internal const int Most = 100;

    private static readonly Type Kind = AccessTools.Inner(typeof(DamageText), "WorldTextInstance");

    private static readonly AccessTools.FieldRef<object, float> Age = AccessTools.FieldRefAccess<float>(Kind, "m_time" +
        "r");

    private static readonly AccessTools.FieldRef<object, float> Life =
        AccessTools.FieldRefAccess<float>(Kind, "m_duration");

    private static readonly AccessTools.FieldRef<object, GameObject> Shape =
        AccessTools.FieldRefAccess<GameObject>(Kind, "m_gui");

    internal static void RemoveFaded(IList texts)
    {
        int before = texts.Count;
        for (int i = texts.Count - 1; i >= 0; i--)
        {
            object text = texts[i];
            if (Age(text) > Life(text))
            {
                Object.Destroy(Shape(text));
                texts.RemoveAt(i);
            }
        }

        AmbienceFeature.Texts.Counter.Count(texts.Count < before);
        if (RuleLog.Due("FloatingTexts.RemoveFaded", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FloatingTexts.RemoveFaded", RuleLog.DetailSeconds, $"FloatingTexts.RemoveFaded: " +
                                                                              $"{texts.Count} of {before} left");
        }
    }

    internal static bool HasRoom(IList texts, float distance, float near)
    {
        bool room = texts.Count < Most || distance < near;
        if (RuleLog.Due("FloatingTexts.HasRoom", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FloatingTexts.HasRoom", RuleLog.DetailSeconds, $"FloatingTexts.HasRoom: {texts.Count} " +
                                                                          $"text(s), {distance:0}m away, returns " +
                                                                          $"{room}");
        }

        return room;
    }
}
