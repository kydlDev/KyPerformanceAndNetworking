// SendKinds.cs - In which class the records of each prefab are sent (NET-05).

// kydl:read-only-observer - it only asks which parts a prefab has; no creature is touched.

using System;
using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>In which class the records of each prefab are sent (NET-05).</summary>
internal static class SendKinds
{
    private static readonly Dictionary<int, SendClass> Kinds = new();

    /// <summary>In which class its prefab goes; a creature that fights goes earlier.</summary>
    internal static SendClass Of(ZDO record)
    {
        int prefab = record.GetPrefab();
        if (!Kinds.TryGetValue(prefab, out SendClass kind))
        {
            GameObject model = ZNetScene.instance.GetPrefab(prefab);
            kind = model == null ? SendClass.Scenery : Of(model);
            if (model != null)
            {
                Kinds[prefab] = kind;
            }
        }

        SendClass now = kind == SendClass.Actor && record.GetBool(ZDOVars.s_haveTargetHash) ? SendClass.Fight : kind;
        if (RuleLog.Due("SendKinds.Of", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendKinds.Of", RuleLog.DetailSeconds, $"SendKinds.Of: prefab={prefab} -> {now}");
        }

        return now;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"SendKinds.Forget: {Kinds.Count} prefab(s)");
        Kinds.Clear();
    }

    // a mod can register its prefabs late, so only a prefab that was found is remembered
    private static SendClass Of(GameObject model)
    {
        SendClass kind = SendClass.Scenery;
        if (HasAny(model, typeof(Character), typeof(Projectile), typeof(Ship), typeof(Vagon), typeof(Fish)))
        {
            kind = SendClass.Actor;
        }
        else if (HasAny(model, typeof(Door), typeof(Container), typeof(CraftingStation), typeof(Smelter),
                     typeof(ItemDrop), typeof(Fireplace), typeof(CookingStation), typeof(Fermenter), typeof(Sign)))
        {
            kind = SendClass.Interactive;
        }
        else if (HasAny(model, typeof(WearNTear), typeof(Piece), typeof(TerrainComp)))
        {
            kind = SendClass.World;
        }
        else
        {
            // trees, rocks and all the rest
        }

        ModLog.Verbose($"SendKinds.Of: {model.name} is {kind}");
        return kind;
    }

    private static bool HasAny(GameObject model, params Type[] parts)
    {
        return RuleLog.Decision("SendKinds.HasAny", Array.Exists(parts, part => model.GetComponent(part) != null));
    }
}
