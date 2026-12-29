// PathLinkRoom.cs - Unused pieces of the path map go sooner when the links between them run out (SIM-12).

using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Creatures.Domain;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Creatures.Infrastructure;

/// <summary>
///     Unused pieces of the path map go sooner when the links between them run out (SIM-12). The links are counted
///     every five seconds, and only the time the game keeps unused pieces changes.
/// </summary>
internal static class PathLinkRoom
{
    private const float LookSeconds = 5f;

    // the pieces are of a type the game keeps to itself
    private static readonly FieldInfo Tiles = AccessTools.Field(typeof(Pathfinding), "m_tiles");
    private static readonly Type Tile = AccessTools.Inner(typeof(Pathfinding), "NavMeshTile");
    private static readonly FieldInfo First = AccessTools.Field(Tile, "m_links1");
    private static readonly FieldInfo Second = AccessTools.Field(Tile, "m_links2");

    private static float _nextLook;
    private static float _usual = float.NaN;

    /// <summary>The links at the last look.</summary>
    internal static int Links { get; private set; }

    internal static void Round(float now)
    {
        Pathfinding paths = Pathfinding.instance;
        bool looks = paths != null && now >= _nextLook;
        if (looks)
        {
            _nextLook = now + LookSeconds;
            _usual = float.IsNaN(_usual) ? paths.m_tileTimeout : _usual;
            Links = ((IDictionary)Tiles.GetValue(paths)).Values.Cast<object>().Sum(LinksOf);
            paths.m_tileTimeout = PathLinks.Keep(Links, _usual);
            WorldFixes.PathRoom.Counter.Count(Links > PathLinks.Plenty);
        }

        if (RuleLog.Due("PathLinkRoom.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PathLinkRoom.Round", RuleLog.DetailSeconds, $"PathLinkRoom.Round: {Links} of " +
                                                                       $"{PathLinks.Most} links, looks={looks}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"PathLinkRoom.Forget: {Links} link(s) at the last look");
        if (Pathfinding.instance != null && !float.IsNaN(_usual))
        {
            Pathfinding.instance.m_tileTimeout = _usual;
        }

        _usual = float.NaN;
        _nextLook = 0f;
        Links = 0;
    }

    private static int LinksOf(object tile)
    {
        return RuleLog.Decision("PathLinkRoom.LinksOf", ((ICollection)First.GetValue(tile)).Count +
                                                        ((ICollection)Second.GetValue(tile)).Count);
    }
}
