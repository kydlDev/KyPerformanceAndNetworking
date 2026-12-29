// WarmthAreas.cs - Only areas with somebody inside are asked in every physics step (FIX-06).

// kydl:read-only-observer - it keeps the list of who is asked short; warmth itself stays the game's work.

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

/// <summary>
///     Only areas with somebody inside are asked in every physics step (FIX-06). The game asks each fire and torch
///     fifty times a second whom it warms, about 4,000 areas with 2,000 torches, and nearly all of them are empty. An
///     area comes back into the list in the moment somebody steps into it.
/// </summary>
internal static class WarmthAreas
{
    private static readonly AccessTools.FieldRef<EffectArea, List<Character>> Inside =
        AccessTools.FieldRefAccess<EffectArea, List<Character>>("m_collidedWithCharacter");

    /// <summary>The empty ones leave the list.</summary>
    internal static void Begin()
    {
        int left = EffectArea.Instances.RemoveAll(one => one is EffectArea area && IsEmpty(area));
        ModLog.Verbose($"WarmthAreas.Begin: {left} empty area(s) left out, {EffectArea.Instances.Count} asked");
    }

    /// <summary>The list is the game's again: every area that is switched on.</summary>
    internal static void End()
    {
        var asked = new HashSet<IMonoUpdater>(EffectArea.Instances);
        var missing = EffectArea.GetAllAreas()
            .Where(area => area != null && area.isActiveAndEnabled && !asked.Contains(area)).ToList();
        EffectArea.Instances.AddRange(missing);
        ModLog.Verbose($"WarmthAreas.End: {missing.Count} area(s) come back, {EffectArea.Instances.Count} asked");
    }

    /// <summary>The game has just put it at the end of the list.</summary>
    internal static void Appeared(EffectArea area)
    {
        int last = EffectArea.Instances.Count - 1;
        bool leaves = last >= 0 && ReferenceEquals(EffectArea.Instances[last], area) && IsEmpty(area);
        if (leaves)
        {
            EffectArea.Instances.RemoveAt(last);
        }

        if (RuleLog.Due("WarmthAreas.Appeared", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WarmthAreas.Appeared", RuleLog.DetailSeconds, $"WarmthAreas.Appeared: {area.name}, " +
                                                                         $"leaves={leaves}");
        }
    }

    /// <summary>Somebody stepped into it, or something the area does not care for.</summary>
    internal static void Entered(EffectArea area)
    {
        bool comes = !IsEmpty(area) && area.isActiveAndEnabled && !EffectArea.Instances.Contains(area);
        if (comes)
        {
            EffectArea.Instances.Add(area);
        }

        if (RuleLog.Due("WarmthAreas.Entered", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WarmthAreas.Entered", RuleLog.DetailSeconds, $"WarmthAreas.Entered: {area.name}, " +
                                                                        $"comes={comes}");
        }
    }

    /// <summary>Before it is asked: the game goes through a copy of the list, so it may leave now.</summary>
    internal static void Asked(EffectArea area)
    {
        List<Character> inside = Inside(area);
        int gone = inside.RemoveAll(creature => creature == null);
        if (inside.Count == 0)
        {
            EffectArea.Instances.Remove(area);
        }

        CreatureFixes.Warmth.Counter.Count(gone > 0);
        if (RuleLog.Due("WarmthAreas.Asked", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WarmthAreas.Asked", RuleLog.DetailSeconds, $"WarmthAreas.Asked: {area.name}, " +
                                                                      $"{inside.Count} inside, gone={gone}");
        }
    }

    /// <summary>
    ///     For the test in the game. Expected outcome: nobody waits for warmth, and no empty area is asked.
    /// </summary>
    internal static (int All, int Asked, int Forgotten, int Empty) Count()
    {
        var asked = new HashSet<IMonoUpdater>(EffectArea.Instances);
        var on = EffectArea.GetAllAreas().Where(area => area != null && area.isActiveAndEnabled).ToList();
        (int, int, int, int) result = (on.Count, asked.Count,
            on.Count(area => !IsEmpty(area) && !asked.Contains(area)),
            on.Count(area => IsEmpty(area) && asked.Contains(area)));
        ModLog.Verbose($"WarmthAreas.Count: returns {result}");
        return result;
    }

    private static bool IsEmpty(EffectArea area)
    {
        return RuleLog.Decision("WarmthAreas.IsEmpty", Inside(area).Count == 0);
    }
}
