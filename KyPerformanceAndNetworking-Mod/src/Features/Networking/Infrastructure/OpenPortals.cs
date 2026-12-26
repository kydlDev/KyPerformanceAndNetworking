// OpenPortals.cs - A portal looks for its partner only among portals with the same name (NET-31).

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using Random = UnityEngine.Random;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     A portal looks for its partner only among portals with the same name (NET-31). Every five seconds the game
///     compares every open portal with every other: 500 open ones are 250,000 comparisons. Which partner it gets stays
///     the game's choice.
/// </summary>
internal static class OpenPortals
{
    private static readonly Func<Game, ZDO, bool> IsConnecting = AccessTools.MethodDelegate<Func<Game, ZDO, bool>>(
        AccessTools.Method(typeof(Game), "IsCurrentlyConnectingPortal"));

    private static readonly Dictionary<string, List<ZDO>> ByName = new();
    private static bool _sorted;

    /// <summary>A round of the game begins: names and partners may have changed.</summary>
    internal static void Begin()
    {
        if (RuleLog.Due("OpenPortals.Begin", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OpenPortals.Begin", RuleLog.DetailSeconds, $"OpenPortals.Begin: {ByName.Count} name(s)");
        }

        ByName.Clear();
        _sorted = false;
    }

    /// <summary>Expected outcome: one of the open portals with this name, chosen by chance; null without any.</summary>
    internal static ZDO Partner(Game game, List<ZDO> portals, ZDO self, string name)
    {
        if (!_sorted)
        {
            Sort(portals);
        }

        List<ZDO> fitting = ByName.TryGetValue(name, out List<ZDO> all)
            ? all.Where(one => one != self && IsOpen(one) && !IsConnecting(game, one)).ToList()
            : new List<ZDO>();
        if (RuleLog.Due("OpenPortals.Partner", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OpenPortals.Partner", RuleLog.DetailSeconds, $"OpenPortals.Partner: {fitting.Count} fit");
        }

        return fitting.Count == 0 ? null : fitting[Random.Range(0, fitting.Count)];
    }

    private static void Sort(List<ZDO> portals)
    {
        foreach (ZDO portal in portals.Where(IsOpen))
        {
            string name = portal.GetString(ZDOVars.s_tag);
            if (!ByName.TryGetValue(name, out List<ZDO> same))
            {
                ByName[name] = same = new List<ZDO>();
            }

            same.Add(portal);
        }

        _sorted = true;
        ModLog.Verbose($"OpenPortals.Sort: {portals.Count} portal(s), {ByName.Count} name(s) of open ones");
    }

    private static bool IsOpen(ZDO portal)
    {
        return RuleLog.Decision("OpenPortals.IsOpen",
            portal.GetConnectionZDOID(ZDOExtraData.ConnectionType.Portal) == ZDOID.None);
    }
}
