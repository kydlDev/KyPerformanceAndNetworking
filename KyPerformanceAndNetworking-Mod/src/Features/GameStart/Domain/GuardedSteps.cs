// GuardedSteps.cs - Which steps of other mods may fail without taking the rest with them? (FND-15)

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.GameStart.Domain;

/// <summary>
///     Which steps of other mods may fail without taking the rest with them (FND-15)? Only those while a world starts,
///     while objects come and go, and of the camera. Never one that saves or loads data: half of that is worse than a
///     stop.
/// </summary>
internal static class GuardedSteps
{
    private static readonly string[] Data = { "Save", "Load", "Serialize", "Write", "Read" };

    /// <summary>The game's methods, as Class.Method.</summary>
    internal static IReadOnlyList<string> Places { get; } = new[]
    {
        "ObjectDB.Awake", "ObjectDB.CopyOtherDB", "ZNetScene.Awake", "DungeonDB.Start", "ZoneSystem.Awake",
        "ZoneSystem.Start", "ZoneSystem.SetupLocations", "EnvMan.Awake", "Game.Awake", "Game.Start",
        "ZNetScene.CreateObjects", "ZNetScene.CreateDestroyObjects", "ZNetScene.RemoveObjects",
        "GameCamera.LateUpdate", "GameCamera.UpdateCamera"
    };

    /// <summary>Expected outcome: true for a step of another mod that has nothing to do with stored data.</summary>
    /// <param name="owner">Who added the step.</param>
    /// <param name="ownGuid">This mod.</param>
    /// <param name="step">The name of the other mod's method.</param>
    internal static bool MayGuard(string owner, string ownGuid, string step)
    {
        bool may = !owner.StartsWith(ownGuid, StringComparison.Ordinal) &&
                   !Data.Any(word => step.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0);
        RuleLog.Verbose($"GuardedSteps.MayGuard: {owner}, {step}, returns {may}");
        return may;
    }
}
