// DirectCalls.cs - The most frequent messages are handed on directly instead of by a slow search (NET-20).

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     The most frequent messages are handed on directly instead of by a slow search (NET-20). The game looks up the
///     parameters of the receiver for every message and calls it by reflection. Nearly all traffic has one form, a
///     packet for a receiver that takes one packet; every other form stays with the game.
/// </summary>
internal static class DirectCalls
{
    // for every receiver: the direct way, or null when it has another form
    private static readonly Dictionary<object, Action<ZRpc, ZPackage>> Known = new();

    internal static FeatureUnit Unit { get; } = FeatureUnits.Make("NET-20", Known.Clear,
        new HarmonyPatchPart("NET-20", typeof(DirectCallPatch), "every message is handed on by a slow search",
            "ZRpc.HandlePackage"));

    /// <summary>Expected outcome: true when the message was handed on; otherwise nothing of it was read.</summary>
    internal static bool Take(ZRpc side, ZPackage package, IDictionary receivers)
    {
        int start = package.GetPos();
        int name = package.ReadInt();
        object receiver = name == 0 ? null : receivers[name];
        Action<ZRpc, ZPackage> direct = receiver == null ? null : WayTo(receiver);
        if (direct == null)
        {
            package.SetPos(start);
        }
        else
        {
            ZPackage content = package.ReadPackage();
            try
            {
                direct(side, content);
            }
            catch (Exception ex)
            {
                // the game tells an error of the receiver from a broken packet by this form
                ModLog.Verbose($"DirectCalls.Take: {ex.GetType().FullName}: {ex.Message}");
                throw new TargetInvocationException(ex);
            }
        }

        Unit.Counter.Count(direct != null);
        return RuleLog.Decision("DirectCalls.Take", direct != null);
    }

    private static Action<ZRpc, ZPackage> WayTo(object receiver)
    {
        if (!Known.TryGetValue(receiver, out Action<ZRpc, ZPackage> way))
        {
            way = AccessTools.Field(receiver.GetType(), "m_action")?.GetValue(receiver) as Action<ZRpc, ZPackage>;
            Known[receiver] = way;
        }

        return RuleLog.Decision("DirectCalls.WayTo", way);
    }
}
