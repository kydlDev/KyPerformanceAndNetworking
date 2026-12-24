// NewPieces.cs - Knows where building pieces were added (FND-01).

using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Buildings.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

/// <summary>Knows where building pieces were added (FND-01): placed by somebody, or loaded.</summary>
internal static class NewPieces
{
    private static readonly ChangeGrid Grid = new();

    /// <summary>Without it nobody may rely on "nothing was added".</summary>
    internal static bool Works => LifecycleRules.IsAttached(BuildingsFeature.Added.State);

    internal static void Added(WearNTear piece)
    {
        Vector3 place = piece.transform.position;
        Grid.Added(place.x, place.z);
        BuildingsFeature.Added.Counter.Count(true);
        if (RuleLog.Due("NewPieces.Added", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NewPieces.Added", RuleLog.DetailSeconds, $"NewPieces.Added: {piece.name} at {place}");
        }
    }

    internal static int NumberAt(Vector3 place)
    {
        return RuleLog.Decision("NewPieces.NumberAt", Grid.NumberAt(place.x, place.z));
    }

    internal static void Forget()
    {
        ModLog.Verbose($"NewPieces.Forget: works={Works}");
        Grid.Clear();
    }
}
