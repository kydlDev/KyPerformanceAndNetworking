// HostileTestHooks.cs - the DrakesTestLab hook that lets creatures attack as in the game.

using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hook that lets creatures attack as in the game. The lab keeps them peaceful in all its tests, so a
///     test that counts what fighting creatures send would count nothing.
/// </summary>
internal static class HostileTestHooks
{
    private const string Lab = "com.drakemods.testlab";
    private static readonly ConfigDefinition Peace = new("TestControls", "CreaturesHostile");

    /// Creatures attack from now on, until the next test begins. Returns whether they do.
    [TestHook("KyPerformanceAndNetworking.creaturesAttack")]
    private static bool CreaturesAttack(bool on)
    {
        bool known = Chainloader.PluginInfos.TryGetValue(Lab, out PluginInfo lab) &&
                     lab.Instance.Config.TryGetEntry(Peace, out ConfigEntry<bool> _);
        if (known && lab.Instance.Config.TryGetEntry(Peace, out ConfigEntry<bool> hostile))
        {
            hostile.Value = on;
        }

        ModLog.Info($"HostileTestHooks.CreaturesAttack: {on}, the lab has the setting={known}");
        return known && on;
    }

    /// <summary>A new test begins: peaceful again.</summary>
    internal static void Reset()
    {
        CreaturesAttack(false);
    }
}
