// ShipSails.cs - The cloth of a sail is only set up again when the sail moved (EXT-03).

using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Movement.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Movement.Infrastructure;

/// <summary>
///     The cloth of a sail is only set up again when the sail moved (EXT-03). The game does it 50 times a second for
///     every ship, also for one that lies in the harbour with its sail furled.
/// </summary>
internal static class ShipSails
{
    /// <summary>The cloth's method; the transpiler finds it in the game's own call.</summary>
    internal static FastInvokeHandler SetUp { get; set; }

    private static readonly AccessTools.FieldRef<Ship, float> Position =
        AccessTools.FieldRefAccess<Ship, float>("m_sailPosition");

    private static readonly object[] Nothing = Array.Empty<object>();
    private static ConditionalWeakTable<Ship, SailMemory> _known = new();

    /// <summary>Stands in the game's method where the cloth was set up in every step.</summary>
    internal static void Changed(object cloth, Ship ship)
    {
        bool must = true;
        try
        {
            must = _known.GetOrCreateValue(ship).MustSet(Position(ship), Time.timeAsDouble);
            MovementFeature.Sails.Counter.Count(must);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"ShipSails: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MovementFeature.Sails, ex);
        }

        if (must)
        {
            SetUp(cloth, Nothing);
        }

        if (RuleLog.Due("ShipSails.Changed", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ShipSails.Changed", RuleLog.DetailSeconds, $"ShipSails.Changed: {ship.name}, set up={must}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"ShipSails.Forget: method known={SetUp != null}");
        _known = new ConditionalWeakTable<Ship, SailMemory>();
    }
}
