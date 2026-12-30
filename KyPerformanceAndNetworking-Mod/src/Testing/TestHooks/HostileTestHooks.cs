// HostileTestHooks.cs - the DrakesTestLab hook that lets creatures be as in the game.

using System.Linq;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hook that lets creatures be as in the game. The lab keeps creatures peaceful in all its tests, so
///     a test that counts what fighting creatures send would count nothing.
/// </summary>
internal static class HostileTestHooks
{
    private const string Lab = "com.drakemods.testlab";
    private static readonly ConfigDefinition Attack = new("TestControls", "CreaturesHostile");

    /// Creatures attack from now on, until the next test begins. Returns whether they do.
    [TestHook("KyPerformanceAndNetworking.creaturesAttack")]
    private static bool CreaturesAttack(bool on)
    {
        Player me = Player.m_localPlayer;
        ModLog.Info($"HostileTestHooks.CreaturesAttack: {on}, unseen={me.InGhostMode()}, flies={me.IsDebugFlying()}");
        if (on)
        {
            me.SetGhostMode(false);
        }

        return Set(Attack, on) && on;
    }

    /// Creatures of one kind hunt the player, as in a raid: they need not see or hear him first. Returns how many do.
    [TestHook("KyPerformanceAndNetworking.creaturesHunt")]
    private static int CreaturesHunt(string prefab)
    {
        Player me = Player.m_localPlayer;
        var hunters = Character.GetAllCharacters()
            .Where(one => one != null && !one.IsDead() && one.name.StartsWith(prefab))
            .Select(one => one.GetComponent<MonsterAI>()).Where(one => one != null).ToList();
        hunters.ForEach(one => one.SetHuntPlayer(true));
        // hunting alone left all of them calm in five runs, so they are woken, too
        hunters.ForEach(one => one.Alert());
        MonsterAI near = hunters.OrderBy(one => Vector3.Distance(one.transform.position, me.transform.position))
            .FirstOrDefault();
        string nearest = near == null
            ? "none"
            : $"{Vector3.Distance(near.transform.position, me.transform.position):0.0} m, " +
              $"senses={near.CanSenseTarget(me)}";
        ModLog.Info($"HostileTestHooks.CreaturesHunt: {hunters.Count} hunt, nearest {nearest}, " +
                    $"flies={me.IsDebugFlying()}");
        ModLog.Info($"HostileTestHooks.CreaturesHunt: owned here " +
                    $"{hunters.Count(one => one.GetComponent<ZNetView>().IsOwner())}, alerted " +
                    $"{hunters.Count(one => one.IsAlerted())}, with a target " +
                    $"{hunters.Count(one => one.GetTargetCreature() != null)}, switched on " +
                    $"{hunters.Count(one => one.enabled)}");
        string targets = string.Join(", ", hunters.GroupBy(one => one.GetTargetCreature() == null
            ? "none"
            : one.GetTargetCreature().name).Select(group => $"{group.Count()} x {group.Key}"));
        ModLog.Info($"HostileTestHooks.CreaturesHunt: targets {targets}; player flies={me.IsDebugFlying()}, " +
                    $"unseen={me.InGhostMode()}");
        return hunters.Count;
    }

    /// <summary>A new test begins: peaceful again.</summary>
    internal static void Reset()
    {
        bool known = Set(Attack, false);
        ModLog.Verbose($"HostileTestHooks.Reset: the lab has the setting={known}");
    }

    private static bool Set(ConfigDefinition what, bool value)
    {
        ConfigEntry<bool> entry = null;
        bool known = Chainloader.PluginInfos.TryGetValue(Lab, out PluginInfo lab) &&
                     lab.Instance.Config.TryGetEntry(what, out entry);
        if (known && entry.Value != value)
        {
            entry.Value = value;
        }

        ModLog.Info($"HostileTestHooks.Set: {what.Key} = {value}, the lab has the setting={known}");
        return known;
    }
}
