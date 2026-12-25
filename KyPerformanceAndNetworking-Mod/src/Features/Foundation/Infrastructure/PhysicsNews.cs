// PhysicsNews.cs - The physics engine hears once per step that things have moved (SIM-26).

using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Integrations.Harmony;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

/// <summary>
///     The physics engine hears once per step that things have moved (SIM-26). The game tells it after every single
///     creature and item that another PC runs. Nothing asks the engine between two of them, so once after all of them
///     gives the same answers. Two features share the game method, so it belongs to the foundation; the saving itself
///     follows "Enable Lighter Movement And Water".
/// </summary>
internal static class PhysicsNews
{
    private const string Lost = "creatures of others tell the engine one by one that they moved";
    private static int _moved;

    internal static FeatureUnit Unit { get; } = FeatureUnits.Make("SIM-26", Forget,
        new HarmonyPatchPart("SIM-26", typeof(PlacesOfOthersPatch), Lost, "ZSyncTransform.SyncPosition"),
        new HarmonyPatchPart("SIM-26", typeof(PhysicsNewsPatch), Lost, "MonoUpdaters.FixedUpdate"));

    /// <summary>Called instead of the game's own message to the engine.</summary>
    internal static void Moved()
    {
        if (ModSettings.LighterMovement.Value)
        {
            _moved++;
        }
        else
        {
            Physics.SyncTransforms();
        }

        if (RuleLog.Due("PhysicsNews.Moved", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PhysicsNews.Moved", RuleLog.DetailSeconds, $"PhysicsNews.Moved: {_moved} in this step");
        }
    }

    /// <summary>All things of others are moved: the engine hears of it before anybody asks it.</summary>
    internal static void Tell()
    {
        if (_moved > 0)
        {
            Physics.SyncTransforms();
        }

        Unit.Counter.Count(_moved > 1);
        if (RuleLog.Due("PhysicsNews.Tell", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PhysicsNews.Tell", RuleLog.DetailSeconds, $"PhysicsNews.Tell: {_moved} thing(s) moved");
        }

        _moved = 0;
    }

    internal static void Forget()
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"PhysicsNews.Forget: {_moved} thing(s)");
        }

        _moved = 0;
    }
}
