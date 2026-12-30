// HostileTestHooks.cs - the DrakesTestLab hook that lets creatures be as in the game.

using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using KydlCore.Common;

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
