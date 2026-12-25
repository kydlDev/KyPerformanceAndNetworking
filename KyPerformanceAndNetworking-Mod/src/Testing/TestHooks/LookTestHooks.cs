// LookTestHooks.cs - the DrakesTestLab hooks of signs and of the list of plants the world is made from.

using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>DrakesTestLab hooks of signs and of the list of plants and rocks the world is made from.</summary>
internal static class LookTestHooks
{
    /// Signs in a row away from the player, one every five metres. Returns how many.
    [TestHook("KyPerformanceAndNetworking.signs")]
    private static int Signs(int count)
    {
        Vector3 from = SceneTestHooks.PlaceHere();
        for (int i = 0; i < count; i++)
        {
            Vector3 at = from + new Vector3(0f, 0f, 5f + i * 5f);
            GameObject sign = SceneTestHooks.Put("sign", at, ZoneSystem.instance.GetGroundHeight(at) + 1f, 1, 0);

            // nothing carries it
            sign.GetComponent<WearNTear>().m_noSupportWear = false;
        }

        return count;
    }

    /// How many signs show no text now.
    [TestHook("KyPerformanceAndNetworking.signsHidden")]
    private static int SignsHidden()
    {
        return SignTexts.Hidden;
    }

    /// Entries that would put two equal plants or rocks on the same spot (FIX-11). Expected in the plain game: none.
    [TestHook("KyPerformanceAndNetworking.doublePlants")]
    private static string DoublePlants()
    {
        var entries = ZoneSystem.instance.m_vegetation.Where(one => one.m_enable && one.m_prefab != null).ToList();
        var equal = entries.GroupBy(one => JsonUtility.ToJson(one)).Where(group => group.Count() > 1)
            .Select(group => $"{group.First().m_prefab.name} x{group.Count()}").ToList();
        var piled = entries.Where(one => one.m_groupSizeMax > 1 && one.m_groupRadius <= 0f)
            .Select(one => one.m_prefab.name).ToList();
        return $"{entries.Count} entries, equal: {(equal.Count == 0 ? "none" : string.Join(", ", equal))}, piled: " +
               $"{(piled.Count == 0 ? "none" : string.Join(", ", piled))}";
    }
}
