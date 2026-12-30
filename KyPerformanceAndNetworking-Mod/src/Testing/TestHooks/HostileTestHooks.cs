// HostileTestHooks.cs - the DrakesTestLab hooks that let creatures and ground be as in the game.

using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks that let creatures and ground be as in the game. The lab keeps creatures peaceful in all its
///     tests, so a test that counts what fighting creatures send would count nothing. It also lifts the limit of 8 m
///     for changed ground, which KyFlat needs, but a test of that limit does not.
/// </summary>
internal static class HostileTestHooks
{
    private const string Lab = "com.drakemods.testlab";
    private static readonly ConfigDefinition Attack = new("TestControls", "CreaturesHostile");
    private static readonly ConfigDefinition Lift = new("World", "LiftTerrainLimit");

    /// Creatures attack from now on, until the next test begins. Returns whether they do.
    [TestHook("KyPerformanceAndNetworking.creaturesAttack")]
    private static bool CreaturesAttack(bool on)
    {
        return Set(Attack, on) && on;
    }

    /// The game's own limit of 8 m counts for changed ground, until the next test begins. Returns whether it does.
    [TestHook("KyPerformanceAndNetworking.groundLimitOfGame")]
    private static bool GroundLimitOfGame(bool on)
    {
        return Set(Lift, !on) && on;
    }

    /// <summary>A new test begins: peaceful again, and KyFlat is flat.</summary>
    internal static void Reset()
    {
        bool known = Set(Attack, false) && Set(Lift, true);
        ModLog.Verbose($"HostileTestHooks.Reset: the lab has both settings={known}");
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
