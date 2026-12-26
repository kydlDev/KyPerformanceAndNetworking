// LookByPlacePatch.cs - What chooses its look by the place it stands in asks for the place only now and then (SIM-33).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Movement.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     What chooses its look by the place it stands in asks for the place only now and then (SIM-33). Without such a
///     place around it, it would ask in every frame for ever.
/// </summary>
[HarmonyPatch(typeof(MaterialVariationWorld), "Update")]
internal static class LookByPlacePatch
{
    private static readonly AskTurns Turns = new();

    internal static void Forget()
    {
        ModLog.Verbose($"LookByPlacePatch.Forget: {Turns.Waiting} asked");
        Turns.Clear();
    }

    internal static bool Prefix(MaterialVariationWorld __instance)
    {
        return RuleLog.Decision("LookByPlacePatch", Turns.MayAsk(__instance.GetInstanceID(), Time.frameCount));
    }
}
