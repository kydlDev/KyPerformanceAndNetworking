// StandingThings.cs - Trees, rocks and logs on unchanged ground are not checked again and again (SIM-14).

using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Buildings.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Movement.Infrastructure;

/// <summary>
///     Trees, rocks and logs on unchanged ground are not checked again and again (SIM-14). The game asks for the ground
///     under each of them twice per round, all the time. The round has a fixed share of the frame, so plants, which are
///     in the same round, also get their turn sooner. What can lie on buildings is left to the game.
/// </summary>
internal static class StandingThings
{
    private const int MostThings = 100000;
    private static readonly Dictionary<int, (int Ground, Vector3 Place)> Standing = new();

    // the number of the ground only rises while this part of the mod works
    private static bool Works => LifecycleRules.IsAttached(BuildingsFeature.Support.State);

    internal static bool Stands(StaticPhysics thing)
    {
        bool stands = !thing.m_checkSolids && Works &&
                      Standing.TryGetValue(thing.GetInstanceID(), out (int Ground, Vector3 Place) last) &&
                      last.Ground == GroundSupport.RevisionAt(last.Place) &&
                      last.Place.Equals(thing.transform.position);
        MovementFeature.Standing.Counter.Count(!stands);
        if (RuleLog.Due("StandingThings.Stands", RuleLog.DetailSeconds))
        {
            RuleLog.Every("StandingThings.Stands", RuleLog.DetailSeconds, $"StandingThings.Stands: {thing.name}, " +
                                                                          $"returns {stands}");
        }

        return stands;
    }

    /// <summary>The game has just done the last of its checks.</summary>
    internal static void Note(StaticPhysics thing)
    {
        Vector3 place = thing.transform.position;
        bool looked = !thing.m_checkSolids && !thing.IsFalling;
        if (looked)
        {
            if (Standing.Count >= MostThings)
            {
                Standing.Clear();
            }

            Standing[thing.GetInstanceID()] = (GroundSupport.RevisionAt(place), place);
        }

        if (RuleLog.Due("StandingThings.Note", RuleLog.DetailSeconds))
        {
            RuleLog.Every("StandingThings.Note", RuleLog.DetailSeconds, $"StandingThings.Note: {thing.name}, " +
                                                                        $"looked={looked}, {Standing.Count} stand");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"StandingThings.Forget: {Standing.Count} thing(s)");
        Standing.Clear();
    }
}
