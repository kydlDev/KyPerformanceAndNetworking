// RivalRules.cs - Another mod replaces the same game method: who does the work? (FND-05)

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>
///     Another mod replaces the same game method: who does the work (FND-05)? The user decided on 2026-12-25: we do,
///     and the part of another performance mod is moved out of the way; making room is a setting. Three things are left
///     alone. A mod that only shares one or two methods with us does something else there, for example a gameplay mod,
///     so its part stays. Its part stays also where half of another mod would be left behind and could damage a world
///     or a message. And where both at once would do a thing twice, ours makes room if the other one stays.
/// </summary>
internal static class RivalRules
{
    /// <summary>A mod that replaces so many of our methods does the same job as we do.</summary>
    internal const int SameKindFrom = 3;

    // the other half of what these do is somewhere else in that mod: guards, its message format, its saving
    private static readonly HashSet<string> NotMoved = new()
    {
        "ZRpc.Invoke", "ZDO.Serialize", "ZDOMan.RPC_ZDOData", "PlayFabZLibWorkQueue.Execute", "ZRoutedRpc.RouteRPC",
        "ZDOExtraData.PrepareSave", "Minimap.GetMapData", "SteamCloud.WriteFile", "TerrainComp.Save",
        "TerrainComp.TryCleanInvalidTCs", "ZoneSystem.CreateLocalZones", "ZoneSystem.SpawnZone",
        "DungeonGenerator.Spawn", "ZNetScene.CreateObjects", "ZNetScene.CreateObjectsSorted",
        "ZNetScene.CreateDestroyObjects", "ZNetScene.RemoveObjects", "ZNetScene.IsAreaReady"
    };

    private static readonly HashSet<string> HappenTwice = new()
    {
        "AudioMan.RegisterLoopingSound", "Beehive.GetTimeSinceLastUpdate", "CookingStation.GetDeltaTime",
        "CookingStation.RPC_AddItem", "DamageText.AddInworldText", "DungeonGenerator.Spawn",
        "EffectList.Create", "Fermenter.RPC_AddItem", "Fireplace.RPC_AddFuel", "Fireplace.UpdateFireplace",
        "Game.UpdateSaving", "ItemDrop.RequestOwn", "MineRock5.CheckSupport", "MineRock5.DamageArea",
        "MineRock5.LoadHealth", "MineRock5.RPC_SetAreaHealth", "Minimap.GetMapData", "MistEmitter.Update",
        "Pickable.Drop", "Pickable.RPC_Pick", "Plant.Grow", "Plant.SUpdate", "PlayFabZLibWorkQueue.Execute",
        "Player.AutoPickup", "Procreation.Procreate", "SapCollector.GetTimeSinceLastUpdate",
        "Ship.UpdateWaterForce", "Smelter.UpdateSmelter", "SmokeSpawner.Spawn", "SpawnSystem.Spawn",
        "StationExtension.StartConnectionEffect", "SteamCloud.WriteFile", "TerrainComp.ApplyToHeightmap",
        "TerrainComp.LevelTerrain", "TerrainComp.RaiseTerrain", "TerrainComp.Save",
        "TerrainComp.TryCleanInvalidTCs", "ZDO.Serialize", "ZDOExtraData.PrepareSave",
        "ZDOMan.FindSectorObjects", "ZDOMan.RPC_ZDOData", "ZNetView.HandleRoutedRPC", "ZNetView.InvokeRPC",
        "ZRoutedRpc.HandleRoutedRPC", "ZRoutedRpc.RPC_RoutedRPC", "ZRoutedRpc.RouteRPC", "ZRpc.Invoke",
        "ZSyncAnimation.RPC_SetTrigger", "ZoneSystem.CreateLocalZones", "ZoneSystem.SpawnZone"
    };

    /// <summary>The methods in which two mods at once would do a thing twice.</summary>
    internal static IReadOnlyCollection<string> DoneTwice => HappenTwice;

    /// <summary>The methods in which another mod always keeps its part.</summary>
    internal static IReadOnlyCollection<string> LeftAlone => NotMoved;

    /// <summary>What happens in this method?</summary>
    /// <param name="method">The game method, as Class.Method.</param>
    /// <param name="stepAside">Does the player want ours to make room everywhere?</param>
    /// <param name="shared">How many of our methods the other mod replaces.</param>
    internal static RivalAnswer Decide(string method, bool stepAside, int shared)
    {
        RivalAnswer answer;
        if (stepAside)
        {
            answer = RivalAnswer.WeMakeRoom;
        }
        else if (shared >= SameKindFrom && !NotMoved.Contains(method))
        {
            answer = RivalAnswer.TheOtherMoves;
        }
        else if (HappenTwice.Contains(method))
        {
            answer = RivalAnswer.WeMakeRoom;
        }
        else
        {
            answer = RivalAnswer.BothStay;
        }

        return RuleLog.Decision("RivalRules.Decide", answer);
    }
}
