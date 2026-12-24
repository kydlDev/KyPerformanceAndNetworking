// CopyKeeper.cs - What was copied for one object goes away together with it (SAV-10).

using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Memory.Infrastructure;

/// <summary>
///     What was copied for one object goes away together with it (SAV-10). Otherwise shapes and materials that nobody
///     uses any more stay in memory until the hourly cleanup, which then takes longer.
/// </summary>
internal sealed class CopyKeeper : MonoBehaviour
{
    private readonly List<Object> _copies = new();

    /// <summary>Only for a copy that was made for this one object and that nobody else can have.</summary>
    internal static void Keep(GameObject holder, Object copy)
    {
        if (copy != null)
        {
            if (!holder.TryGetComponent(out CopyKeeper keeper))
            {
                keeper = holder.AddComponent<CopyKeeper>();
            }

            keeper._copies.Add(copy);
        }

        MemoryFeature.Copies.Counter.Count(copy != null);
        if (RuleLog.Due("CopyKeeper.Keep", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CopyKeeper.Keep", RuleLog.DetailSeconds, $"CopyKeeper.Keep: {holder.name} keeps {copy}");
        }
    }

    private void OnDestroy()
    {
        _copies.ForEach(Destroy);
        if (RuleLog.Due("CopyKeeper.OnDestroy", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CopyKeeper.OnDestroy", RuleLog.DetailSeconds, $"CopyKeeper.OnDestroy: {name} lets " +
                $"{_copies.Count} go");
        }
    }
}
