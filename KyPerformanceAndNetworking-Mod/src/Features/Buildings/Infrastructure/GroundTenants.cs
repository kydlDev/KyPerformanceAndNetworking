// GroundTenants.cs - All pieces on a piece of ground are one group (SIM-05).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

/// <summary>
///     All pieces on a piece of ground are one group (SIM-05). In the game every piece adds itself to a list of calls
///     that is copied each time, and searched and copied again when the piece goes. For the 5,000th piece of a town
///     that is 40 KB of garbage, twice. Here the ground knows one call, and that one knows the pieces. A piece that
///     goes leaves its group at once: before, the groups of a base kept 1.4 million parts of things that were long
///     gone, after three walks away from it and back (2026-12-27).
/// </summary>
internal static class GroundTenants
{
    // when nobody tells which piece goes, a group is cleaned when it has grown to twice its living size
    private const int SmallGroup = 64;

    private static readonly MethodInfo Clear = AccessTools.Method(typeof(WearNTear), "ClearCachedSupport");

    private static readonly Action<WearNTear> ClearSupport =
        AccessTools.MethodDelegate<Action<WearNTear>>(Clear);

    private static readonly AccessTools.FieldRef<WearNTear, Heightmap> GameLink =
        AccessTools.FieldRefAccess<WearNTear, Heightmap>("m_connectedHeightMap");

    private static readonly Dictionary<Heightmap, Group> Groups = new();
    private static readonly Dictionary<WearNTear, Group> Homes = new();

    /// <summary>Expected outcome: true when the piece belongs to a group now; false leaves it to the game.</summary>
    internal static bool Join(WearNTear piece)
    {
        var ground = Heightmap.FindHeightmap(piece.transform.position);
        if (ground != null)
        {
            Group group = GroupOf(ground);
            group.Add(piece);
            Homes[piece] = group;
        }

        BuildingsFeature.Tenants.Counter.Count(ground != null);
        if (RuleLog.Due("GroundTenants.Join", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundTenants.Join", RuleLog.DetailSeconds, $"GroundTenants.Join: {piece.name}, " +
                                                                       $"ground={ground != null}, {Groups.Count} " +
                                                                       $"group(s)");
        }

        return ground != null;
    }

    /// <summary>The piece falls, is taken down or is out of reach.</summary>
    internal static void Gone(WearNTear piece)
    {
        bool known = Homes.TryGetValue(piece, out Group group);
        if (known)
        {
            group.Remove(piece);
            Homes.Remove(piece);
        }

        if (RuleLog.Due("GroundTenants.Gone", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundTenants.Gone", RuleLog.DetailSeconds, $"GroundTenants.Gone: known={known}, " +
                                                                       $"{Homes.Count} left");
        }
    }

    /// <summary>
    ///     The world ends, or the feature is switched off: then every piece is linked the game's way again.
    /// </summary>
    internal static void Forget()
    {
        ModLog.Verbose($"GroundTenants.Forget: {Groups.Count} group(s)");
        foreach (KeyValuePair<Heightmap, Group> one in Groups.Where(one => one.Key != null && ZNet.instance != null))
        {
            one.Value.GiveBack(one.Key);
        }

        Groups.Clear();
        Homes.Clear();
    }

    private static Group GroupOf(Heightmap ground)
    {
        if (!Groups.TryGetValue(ground, out Group group))
        {
            Groups.Keys.Where(one => one == null).ToList().ForEach(gone => Groups.Remove(gone));
            group = new Group();
            Groups[ground] = group;
            ground.m_clearConnectedWearNTearCache += group.GroundChanged;
        }

        if (RuleLog.Due("GroundTenants.GroupOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundTenants.GroupOf", RuleLog.DetailSeconds, $"GroundTenants.GroupOf: {Groups.Count} " +
                                                                          $"group(s)");
        }

        return group;
    }

    private sealed class Group
    {
        private readonly HashSet<WearNTear> _pieces = new();
        private int _cleanAt = SmallGroup;

        internal void Add(WearNTear piece)
        {
            if (_pieces.Count >= _cleanAt)
            {
                _pieces.RemoveWhere(one => one == null);
                _cleanAt = Math.Max(SmallGroup, Units.Twice * _pieces.Count);
            }

            _pieces.Add(piece);
            if (RuleLog.Due("GroundTenants.Add", RuleLog.DetailSeconds))
            {
                RuleLog.Every("GroundTenants.Add", RuleLog.DetailSeconds, $"GroundTenants.Add: {_pieces.Count} " +
                                                                          $"piece(s), cleans at {_cleanAt}");
            }
        }

        internal void Remove(WearNTear piece)
        {
            _pieces.Remove(piece);
            if (RuleLog.Due("GroundTenants.Remove", RuleLog.DetailSeconds))
            {
                RuleLog.Every("GroundTenants.Remove", RuleLog.DetailSeconds, $"GroundTenants.Remove: {_pieces.Count} " +
                                                                             $"left");
            }
        }

        internal void GroundChanged()
        {
            _pieces.RemoveWhere(one => one == null);
            foreach (WearNTear piece in _pieces)
            {
                ClearSupport(piece);
            }

            ModLog.Verbose($"GroundTenants.GroundChanged: {_pieces.Count} piece(s)");
        }

        internal void GiveBack(Heightmap ground)
        {
            ground.m_clearConnectedWearNTearCache -= GroundChanged;
            foreach (WearNTear piece in _pieces.Where(one => one != null))
            {
                WearNTear own = piece;
                GameLink(own) = ground;
                ground.m_clearConnectedWearNTearCache +=
                    (Action)Delegate.CreateDelegate(typeof(Action), own, Clear);
            }

            ModLog.Verbose($"GroundTenants.GiveBack: {_pieces.Count} piece(s)");
        }
    }
}
