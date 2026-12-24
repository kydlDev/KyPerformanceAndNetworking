// DepositShapes.cs - A deposit that lost several parts in a frame gets its new shape once (EXT-01).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Mining.Infrastructure;

/// <summary>
///     A deposit that lost several parts in a frame gets its new shape once (EXT-01). The game builds the whole shape
///     again for every single part. The part itself stops being solid at once, as in the game.
/// </summary>
internal static class DepositShapes
{
    private static readonly MethodInfo PartAt = AccessTools.Method(typeof(MineRock5), "GetHitArea");

    private static readonly FieldInfo Health = AccessTools.Field(PartAt.ReturnType, "m_health");
    private static readonly FieldInfo Solid = AccessTools.Field(PartAt.ReturnType, "m_collider");

    private static readonly Action<MineRock5> Build =
        AccessTools.MethodDelegate<Action<MineRock5>>(AccessTools.Method(typeof(MineRock5), "UpdateMesh"));

    private static readonly HashSet<MineRock5> Changed = new();

    /// <summary>The owner told everybody that a part has another health.</summary>
    internal static void PartChanged(MineRock5 deposit, int index, float health)
    {
        object part = PartAt.Invoke(deposit, new object[] { index });
        if (part != null)
        {
            Health.SetValue(part, health);
            ((Collider)Solid.GetValue(part)).gameObject.SetActive(health > 0f);
        }

        bool first = Changed.Add(deposit);
        MiningFeature.Shapes.Counter.Count(first);
        if (RuleLog.Due("DepositShapes.PartChanged", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DepositShapes.PartChanged", RuleLog.DetailSeconds, $"DepositShapes.PartChanged: " +
                                                                              $"{deposit.name} part {index}, health " +
                                                                              $"{health:0}, first={first}");
        }
    }

    internal static void Round(float now)
    {
        if (Changed.Count > 0)
        {
            foreach (MineRock5 deposit in Changed.Where(deposit => deposit != null).ToList())
            {
                Build(deposit);
            }

            Changed.Clear();
        }

        if (RuleLog.Due("DepositShapes.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DepositShapes.Round", RuleLog.DetailSeconds, $"DepositShapes.Round: at {now:0}s, " +
                                                                        $"{Changed.Count} left");
        }
    }

    /// <summary>The feature is switched off or the world ends.</summary>
    internal static void Finish()
    {
        ModLog.Verbose($"DepositShapes.Finish: {Changed.Count} deposit(s)");
        Round(0f);
    }
}
