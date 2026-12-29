// Picks.cs - A bush or crop is picked: who wants to know, and a server without a player can do it too (FIX-29).

// kydl:read-only-observer - only asks for the number of a player, never moves anybody.

using System;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

/// <summary>
///     A bush or crop is picked: who wants to know, and a server without a player can do it too (FIX-29). The owner of
///     a bush picks it and asks for the player of his PC, only for an effect. A dedicated server owns what lies around
///     the middle of the world and has no player, so nothing would drop.
/// </summary>
internal static class Picks
{
    internal static FeatureUnit Unit { get; } = FeatureUnits.Make("FIX-29", () => { },
        new HarmonyPatchPart("FIX-29", typeof(PickPatch), "berries that a server owns cannot be picked",
            "Pickable.RPC_Pick"));

    /// <summary>Something is being picked by the player with this number.</summary>
    internal static Action<Pickable, long> Begins { get; set; }

    /// <summary>It is picked, or an error ended it.</summary>
    internal static Action Ends { get; set; }

    /// <summary>The number of a player; none when this PC has no player.</summary>
    internal static ZDOID IdOf(Character player)
    {
        bool there = player != null;
        Unit.Counter.Count(!there);
        return RuleLog.Decision("Picks.IdOf", there ? player.GetZDOID() : ZDOID.None);
    }
}
