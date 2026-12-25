// FootContactsPatch.cs - Touching bodies are looked at without a new list each time (HRD-01).

// kydl:read-only-observer - it notes the same ground the game would note; the game moves the creature.

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Creatures.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Touching bodies are looked at without a new list each time (HRD-01).</summary>
[HarmonyPatch(typeof(Character), "OnCollisionStay")]
internal static class FootContactsPatch
{
    internal static bool Prefix(Character __instance, Collision collision, out FootContacts.Footing __state)
    {
        bool run = false;
        __state = default;
        try
        {
            if (FootContacts.Matters(__instance))
            {
                __state = FootContacts.Look(__instance, collision);
                run = CheckMode.GameRunsToo(CreaturesFeature.Contacts);
                if (!run)
                {
                    FootContacts.Set(__instance, __state);
                }

                CreaturesFeature.Contacts.Counter.Count(!run);
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"FootContactsPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(CreaturesFeature.Contacts, ex);
            run = !LifecycleRules.IsAttached(CreaturesFeature.Contacts.State);
        }

        if (RuleLog.Due("FootContactsPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FootContactsPatch", RuleLog.DetailSeconds, $"FootContactsPatch: the game's method " +
                                                                      $"runs={run}");
        }

        return run;
    }

    internal static void Postfix(Character __instance, FootContacts.Footing __state, bool __runOriginal)
    {
        bool compare = CheckMode.CanCompare(CreaturesFeature.Contacts, __runOriginal);
        if (compare)
        {
            CreaturesFeature.Contacts.Compare(__state.Same(FootContacts.Now(__instance)), $"{__instance.name} stands " +
                $"on something else, slope ours={__state.Normal.y:0.000}");
        }

        if (RuleLog.Due("FootContactsPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FootContactsPatch.Postfix", RuleLog.DetailSeconds, $"FootContactsPatch.Postfix: {compare}");
        }
    }
}
