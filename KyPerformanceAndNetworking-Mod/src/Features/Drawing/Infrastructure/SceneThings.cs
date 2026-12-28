// SceneThings.cs - All objects of the scene as they are now, copied in one go (REN-07, 08, 14, BIO-02, BIO-03).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     All objects of the scene as they are now, copied in one go. A copy of 100,000 takes less than a millisecond; to
///     ask each of them something takes 30, so whoever needs that does it bit by bit.
/// </summary>
internal static class SceneThings
{
    private static readonly AccessTools.FieldRef<ZNetScene, Dictionary<ZDO, ZNetView>> All =
        AccessTools.FieldRefAccess<ZNetScene, Dictionary<ZDO, ZNetView>>("m_instances");

    /// <summary>Expected outcome: how many there are; the array only grows, and what is behind them is empty.</summary>
    internal static int Copy(ref ZNetView[] things)
    {
        Dictionary<ZDO, ZNetView>.ValueCollection all = All(ZNetScene.instance).Values;
        if (things.Length < all.Count)
        {
            things = new ZNetView[all.Count + all.Count / Units.Quarter];
        }

        all.CopyTo(things, 0);
        Array.Clear(things, all.Count, things.Length - all.Count);
        return RuleLog.Decision("SceneThings.Copy", all.Count);
    }
}
