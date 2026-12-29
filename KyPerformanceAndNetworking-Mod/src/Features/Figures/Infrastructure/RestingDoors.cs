// RestingDoors.cs - The animation of a door that stands still is off (SIM-30).

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Figures.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Figures.Infrastructure;

/// <summary>
///     The animation of a door that stands still is off (SIM-30): the engine moves every door of a town in every frame,
///     also those nobody touches. It is on again before the game moves the door. The game reads from the animation
///     whether a door can be used, so a door that no longer knows its state is left alone for good.
/// </summary>
internal static class RestingDoors
{
    private const int LeastTidy = 256;

    private static readonly AccessTools.FieldRef<Door, Animator> Movement =
        AccessTools.FieldRefAccess<Door, Animator>("m_animator");

    private static readonly AccessTools.FieldRef<Door, ZNetView> View =
        AccessTools.FieldRefAccess<Door, ZNetView>("m_nview");

    private static readonly AccessTools.FieldRef<Door, uint> Seen =
        AccessTools.FieldRefAccess<Door, uint>("m_lastDataRevision");

    private static readonly HashSet<Animator> Resting = new();
    private static bool _forgets;
    private static int _tidyAt = LeastTidy;

    /// <summary>The game is about to look at the data of the door.</summary>
    internal static void Before(Door door)
    {
        Animator animator = Movement(door);
        bool changed = animator != null && !animator.enabled && View(door).IsValid() &&
                       View(door).GetZDO().DataRevision != Seen(door);
        bool wakes = changed && Resting.Remove(animator);
        if (wakes)
        {
            animator.enabled = true;
        }

        if (RuleLog.Due("RestingDoors.Before", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RestingDoors.Before", RuleLog.DetailSeconds,
                $"RestingDoors.Before: {door.name}, wakes={wakes}");
        }
    }

    /// <summary>The game has looked at the data of the door.</summary>
    internal static void After(Door door)
    {
        Animator animator = Movement(door);
        bool moves = !_forgets && animator != null && animator.enabled;
        bool rests = moves && View(door).IsValid() && Still(door, animator);
        if (rests)
        {
            Rest(door, animator);
        }

        FiguresFeature.Doors.Counter.Count(!rests);
        if (RuleLog.Due("RestingDoors.After", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RestingDoors.After", RuleLog.DetailSeconds,
                $"RestingDoors.After: {door.name}, rests={rests}, {Resting.Count} door(s) rest");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"RestingDoors.Forget: {Resting.Count} door(s), stopped={_forgets}");
        foreach (Animator animator in Resting.Where(one => one != null))
        {
            animator.enabled = true;
        }

        Resting.Clear();
        _forgets = false;
        _tidyAt = LeastTidy;
    }

    private static bool Still(Door door, Animator animator)
    {
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        return RuleLog.Decision("RestingDoors.Still", animator.isInitialized &&
                                                      DoorRest.StandsStill(animator.IsInTransition(0),
                                                          state.IsTag(Tag(door)), state.loop, state.length,
                                                          state.normalizedTime));
    }

    private static string Tag(Door door)
    {
        bool open = View(door).GetZDO().GetInt(ZDOVars.s_state) != 0;
        return RuleLog.Decision("RestingDoors.Tag", open ? "open" : "closed");
    }

    // the state must still be known while the animation is off, otherwise nobody could use the door
    private static void Rest(Door door, Animator animator)
    {
        animator.keepAnimatorStateOnDisable = true;
        animator.enabled = false;
        bool known = animator.GetCurrentAnimatorStateInfo(0).IsTag(Tag(door));
        if (known)
        {
            Resting.Add(animator);
            Tidy();
        }
        else
        {
            animator.enabled = true;
            _forgets = true;
            ModLog.Warn($"RestingDoors.Rest: {door.name} forgets its state, so all doors stay animated.");
        }

        ModLog.Verbose($"RestingDoors.Rest: {door.name}, known={known}");
    }

    // doors that are gone leave the list
    private static void Tidy()
    {
        if (Resting.Count >= _tidyAt)
        {
            Resting.RemoveWhere(one => one == null);
            _tidyAt = Mathf.Max(LeastTidy, Resting.Count * Units.Twice);
        }

        ModLog.Verbose($"RestingDoors.Tidy: {Resting.Count} door(s), next at {_tidyAt}");
    }
}
