// WearTestHooks.cs - the DrakesTestLab hook that tells why building pieces are still checked.

using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Buildings.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>DrakesTestLab hook that tells why building pieces are still checked instead of asleep (SIM-27).</summary>
internal static class WearTestHooks
{
    private const int Kinds = 12;

    /// How many pieces sleep, and why do the others not? The log has the kinds. Returns the numbers.
    [TestHook("KyPerformanceAndNetworking.wearWhy")]
    private static string WearWhy()
    {
        var all = WearNTear.GetAllInstances().Select(piece => (Why: SleepingPieces.Why(piece, Time.time),
            Kind: Utils.GetPrefabName(piece.gameObject))).ToList();
        string text = string.Join(", ", all.GroupBy(one => one.Why).OrderByDescending(one => one.Count())
            .Select(one => $"{one.Key}: {one.Count()}"));
        ModLog.Info($"WearWhy: {all.Count} piece(s), {text}");
        foreach (IGrouping<(string Why, string Kind), (string Why, string Kind)> kind in all
                     .Where(one => one.Why != SleepingPieces.Asleep).GroupBy(one => (one.Why, one.Kind))
                     .OrderByDescending(one => one.Count()).Take(Kinds))
        {
            ModLog.Info($"WearWhy kind: {kind.Key.Why}, {kind.Key.Kind}: {kind.Count()}");
        }

        return $"pieces {all.Count}, {text}";
    }
}
