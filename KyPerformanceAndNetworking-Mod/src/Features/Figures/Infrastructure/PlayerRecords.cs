// PlayerRecords.cs - What the record of a player tells: that he is one, how far away, and what he wears (CRW-10).

using System.Linq;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Figures.Infrastructure;

/// <summary>What the record of a player tells: that he is one, how far away, and what he wears (CRW-10).</summary>
internal static class PlayerRecords
{
    private const int FirstPrime = 17;
    private const int Prime = 31;

    private static readonly int[] Clothes =
    {
        ZDOVars.s_modelIndex, ZDOVars.s_helmetItem, ZDOVars.s_chestItem, ZDOVars.s_legItem, ZDOVars.s_shoulderItem,
        ZDOVars.s_utilityItem, ZDOVars.s_hairItem, ZDOVars.s_beardItem, ZDOVars.s_rightItem, ZDOVars.s_leftItem,
        ZDOVars.s_rightBackItem, ZDOVars.s_leftBackItem
    };

    internal static bool IsPlayer(ZDO record)
    {
        return RuleLog.Decision("PlayerRecords.IsPlayer",
            Game.instance != null && record.GetPrefab() == Game.instance.m_playerPrefab.name.GetStableHashCode());
    }

    internal static float Metres(ZDO record)
    {
        return RuleLog.Decision("PlayerRecords.Metres",
            Vector3.Distance(record.GetPosition(), ZNet.instance.GetReferencePosition()));
    }

    /// <summary>The same number for the same clothes.</summary>
    internal static int ClothesOf(ZDO record)
    {
        return RuleLog.Decision("PlayerRecords.ClothesOf",
            Clothes.Aggregate(FirstPrime, (sum, one) => unchecked(sum * Prime + record.GetInt(one))));
    }
}
