// StateTestHooks.cs - the DrakesTestLab hooks that make slow frames, a fight and far things, and count the answer.

// kydl:read-only-observer - it only sets the time of the last fight and counts things; it drives nobody.

using System.Linq;
using System.Threading;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>DrakesTestLab hooks that make slow frames, a fight and far things, and count the answer.</summary>
internal static class StateTestHooks
{
    private const float FightSeconds = 10f;
    private const float Row = 2f;

    private static readonly AccessTools.FieldRef<MusicMan, float> FightTime =
        AccessTools.FieldRefAccess<MusicMan, float>("m_combatTimer");

    private static int _slowMs;
    private static bool _fights;

    /// Every frame takes so many milliseconds longer from now on; 0 ends it. Returns them.
    [TestHook("KyPerformanceAndNetworking.slowFrames")]
    internal static int SlowFrames(int milliseconds)
    {
        _slowMs = milliseconds;
        Listen();
        return milliseconds;
    }

    /// The player is in a fight, as the music of the game sees it, until it is switched off.
    [TestHook("KyPerformanceAndNetworking.fight")]
    internal static bool Fight(bool on)
    {
        _fights = on;
        FightTime(MusicMan.instance) = on ? FightSeconds : 0f;
        Listen();
        return on;
    }

    /// How many steps "Keep A Steady Frame Rate" has taken away from the far picture.
    [TestHook("KyPerformanceAndNetworking.qualitySteps")]
    private static int QualityStepsNow()
    {
        ModLog.Info($"StateTestHooks.QualitySteps: {QualitySteps.Text()}");
        return QualitySteps.Taken;
    }

    /// How many heaps of an item lie on the ground.
    [TestHook("KyPerformanceAndNetworking.heaps")]
    private static int Heaps(string prefab)
    {
        return Object.FindObjectsByType<ItemDrop>(FindObjectsSortMode.None)
            .Count(one => Utils.GetPrefabName(one.gameObject) == prefab);
    }

    /// Items in rows so many metres in front of the player. Returns how many.
    [TestHook("KyPerformanceAndNetworking.itemsFar")]
    private static int ItemsFar(string prefab, int count, float metres)
    {
        ItemDrop source = ZNetScene.instance.GetPrefab(prefab).GetComponent<ItemDrop>();
        Vector3 from = SceneTestHooks.PlaceHere();
        for (int i = 0; i < count; i++)
        {
            Vector3 at = from + new Vector3((i % 10 - 5) * Row, 0f, metres + i / 10 * Row);
            at.y = ZoneSystem.instance.GetGroundHeight(at) + 1f;
            ItemDrop.ItemData item = source.m_itemData.Clone();
            item.m_dropPrefab = source.gameObject;
            ItemDrop.DropItem(item, 1, at, Quaternion.identity);
        }

        return count;
    }

    /// How many of these items on the ground cast a shadow.
    [TestHook("KyPerformanceAndNetworking.itemShadows")]
    private static int ItemShadows(string prefab)
    {
        int shadows = Object.FindObjectsByType<ItemDrop>(FindObjectsSortMode.None)
            .Where(one => Utils.GetPrefabName(one.gameObject) == prefab)
            .Count(one => one.GetComponentsInChildren<Renderer>()
                .Any(part => part.enabled && part.shadowCastingMode != ShadowCastingMode.Off));
        ModLog.Info($"StateTestHooks.ItemShadows: {prefab}, returns {shadows}");
        return shadows;
    }

    private static void Listen()
    {
        FeatureBook.Quit(Round);
        if (_slowMs > 0 || _fights)
        {
            FeatureBook.Listen(Round);
        }
    }

    private static void Round(float now)
    {
        if (_slowMs > 0)
        {
            Thread.Sleep(_slowMs);
        }

        if (_fights && MusicMan.instance != null)
        {
            FightTime(MusicMan.instance) = FightSeconds;
        }
    }
}
