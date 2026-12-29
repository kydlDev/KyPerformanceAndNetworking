// LandTestHooks.cs - the DrakesTestLab hooks that make land twice and compare it (STR-32).

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks that make land twice and compare it (STR-32): the same seed must give the same land.
/// </summary>
internal static class LandTestHooks
{
    private static readonly AccessTools.FieldRef<ZDOMan, Dictionary<ZDOID, ZDO>> Records =
        AccessTools.FieldRefAccess<ZDOMan, Dictionary<ZDOID, ZDO>>("m_objectsByID");

    private static readonly AccessTools.FieldRef<ZoneSystem, HashSet<Vector2s>> Made =
        AccessTools.FieldRefAccess<ZoneSystem, HashSet<Vector2s>>("m_generatedZones");

    private static readonly FieldInfo Zones = AccessTools.Field(typeof(ZoneSystem), "m_zones");
    private static List<string> _before = new();

    /// Remembers what stands in the zone so many zones east of the player. Returns how many things.
    [TestHook("KyPerformanceAndNetworking.landRemember")]
    private static int LandRemember(int away)
    {
        _before = Lines(ZoneAway(away));
        return _before.Count;
    }

    /// Takes everything away that stands there. Returns how many things; -1 when the zone has a place of the game.
    [TestHook("KyPerformanceAndNetworking.landClear")]
    private static int LandClear(int away)
    {
        Vector2s zone = ZoneAway(away);
        if (ZoneSystem.instance.m_locationInstances.ContainsKey(zone))
        {
            return -1;
        }

        List<ZDO> gone = Records(ZDOMan.instance).Values
            .Where(one => ZoneSystem.GetZone(one.GetPosition()).Equals(zone)).ToList();
        foreach (ZDO record in gone)
        {
            record.SetOwner(ZDOMan.GetSessionID());
            ZNetView view = ZNetScene.instance.FindInstance(record);
            if (view != null)
            {
                ZNetScene.instance.Destroy(view.gameObject);
            }
            else
            {
                ZDOMan.instance.DestroyZDO(record);
            }
        }

        return gone.Count;
    }

    /// The game makes the land of that zone again, as if nobody had ever been there. Call it a second after landClear.
    [TestHook("KyPerformanceAndNetworking.landAgain")]
    private static bool LandAgain(int away)
    {
        Vector2s zone = ZoneAway(away);
        var zones = (IDictionary)Zones.GetValue(ZoneSystem.instance);
        object data = zones[zone];
        if (data != null)
        {
            Object.Destroy((GameObject)AccessTools.Field(data.GetType(), "m_root").GetValue(data));
            zones.Remove(zone);
        }

        return Made(ZoneSystem.instance).Remove(zone);
    }

    /// Is the land of that zone made, and no plant of it on its way?
    [TestHook("KyPerformanceAndNetworking.landIsMade")]
    private static bool LandIsMade(int away)
    {
        return Made(ZoneSystem.instance).Contains(ZoneAway(away)) && !NewLand.Works;
    }

    /// Does the same stand there as at landRemember? Returns "same" or the first differences.
    [TestHook("KyPerformanceAndNetworking.landSame")]
    private static string LandSame(int away)
    {
        List<string> now = Lines(ZoneAway(away));
        string[] gone = _before.Except(now).Take(3).ToArray();
        string[] added = now.Except(_before).Take(3).ToArray();
        string text = gone.Length + added.Length == 0 && now.Count == _before.Count
            ? "same"
            : $"{_before.Count} before, {now.Count} now; gone: {string.Join(" / ", gone)}; new: " +
              $"{string.Join(" / ", added)}";
        ModLog.Info($"LandTestHooks.LandSame: {now.Count} thing(s), {text}");
        return text;
    }

    private static Vector2s ZoneAway(int away)
    {
        Vector2s here = ZoneSystem.GetZone(Player.m_localPlayer.transform.position);
        return new Vector2s(here.x + away, here.y);
    }

    private static List<string> Lines(Vector2s zone)
    {
        return Records(ZDOMan.instance).Values.Where(one => IsLand(one, zone, 0)).Select(Line)
            .OrderBy(line => line, StringComparer.Ordinal).ToList();
    }

    /// Everything that stands in the zones around a place, as one number; nothing that moves. Returns "count hash".
    [TestHook("KyPerformanceAndNetworking.landAs")]
    private static string LandAs(int x, int z, int zones)
    {
        Vector2s middle = ZoneSystem.GetZone(new Vector3(x, 0f, z));
        var lines = Records(ZDOMan.instance).Values.Where(one => IsLand(one, middle, zones)).Select(Line)
            .OrderBy(line => line, StringComparer.Ordinal).ToList();
        string text = $"{lines.Count} {string.Join("|", lines).GetStableHashCode()}";
        ModLog.Info($"LandTestHooks.LandAs: {x}/{z}, {zones} zone(s): {text}");
        return text;
    }

    private static bool IsLand(ZDO record, Vector2s middle, int zones)
    {
        Vector2s zone = ZoneSystem.GetZone(record.GetPosition());
        bool near = Mathf.Abs(zone.x - middle.x) <= zones && Mathf.Abs(zone.y - middle.y) <= zones;
        GameObject model = near ? ZNetScene.instance.GetPrefab(record.GetPrefab()) : null;
        return model != null && model.GetComponent<Rigidbody>() == null &&
               model.GetComponent<RandomFlyingBird>() == null;
    }

    private static string Line(ZDO record)
    {
        Vector3 place = record.GetPosition();
        Vector3 turn = record.GetRotation().eulerAngles;
        return string.Format(CultureInfo.InvariantCulture, "{0} {1:0.00} {2:0.00} {3:0.00} {4:0} {5:0.00}",
            record.GetPrefab(), place.x, place.y, place.z, turn.y, record.GetVec3(ZDOVars.s_scaleHash, Vector3.one).x);
    }
}
