// LandTestHooks.cs - the DrakesTestLab hook that compares land made in two ways (STR-32).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hook that compares land made in two ways (STR-32): the same seed must give the same land.
/// </summary>
internal static class LandTestHooks
{
    private static readonly AccessTools.FieldRef<ZDOMan, Dictionary<ZDOID, ZDO>> Records =
        AccessTools.FieldRefAccess<ZDOMan, Dictionary<ZDOID, ZDO>>("m_objectsByID");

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
