// RoomsByTime.cs - A dungeon that was made before is put together over several frames (STR-14).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     A dungeon that was made before is put together over several frames (STR-14). The game places all rooms in the
///     frame in which the last model was read. Every room has its own number for its random parts, so the result is the
///     same. The zone counts as loading until all rooms are in, so creatures and chests wait for their floor.
/// </summary>
internal static class RoomsByTime
{
    private const double PlayMs = 4d;
    private const double LoadingMs = 30d;

    private static readonly FieldInfo Rooms = AccessTools.Field(typeof(DungeonGenerator), "m_loadedRooms");
    private static readonly FieldInfo Model = AccessTools.Field(Rooms.FieldType.GetElementType(), "m_roomData");
    private static readonly FieldInfo Spot = AccessTools.Field(Rooms.FieldType.GetElementType(), "m_position");
    private static readonly FieldInfo Turn = AccessTools.Field(Rooms.FieldType.GetElementType(), "m_rotation");

    private static readonly Action<DungeonGenerator> Release =
        AccessTools.MethodDelegate<Action<DungeonGenerator>>(AccessTools.Method(typeof(DungeonGenerator),
            "ReleaseHeldReferences"));

    private static readonly MethodInfo Place = AccessTools.Method(typeof(DungeonGenerator),
        "PlaceRoom", new[]
        {
            typeof(DungeonDB.RoomData), typeof(Vector3), typeof(Quaternion), typeof(RoomConnection),
            typeof(ZoneSystem.SpawnMode)
        });

    private static readonly LinkedList<(DungeonGenerator Dungeon, int Next)> Waiting = new();
    private static readonly Stopwatch Clock = new();
    private static bool _leaving;

    /// <summary>All models of the dungeon are there. The first room comes in the next frame.</summary>
    internal static void Begin(DungeonGenerator dungeon)
    {
        Waiting.AddLast((dungeon, 0));
        ModLog.Verbose($"RoomsByTime.Begin: {dungeon.name} with {RoomsOf(dungeon)?.Length} rooms, {Waiting.Count} " +
                       $"dungeon(s)");
    }

    /// <summary>Are rooms of it still missing? Not when it is going away itself.</summary>
    internal static bool IsWaiting(DungeonGenerator dungeon)
    {
        bool waiting = !_leaving && Waiting.Any(one => ReferenceEquals(one.Dungeon, dungeon));
        ModLog.Verbose($"RoomsByTime.IsWaiting: returns {waiting}");
        return waiting;
    }

    /// <summary>The dungeon goes away: the game gives its models back now.</summary>
    internal static void Leaves(DungeonGenerator dungeon, bool leaving)
    {
        _leaving = leaving;
        ModLog.Verbose($"RoomsByTime.Leaves: {dungeon.name}, leaving={leaving}");
    }

    internal static void Round(float now)
    {
        if (Waiting.Count > 0)
        {
            double budget = SpareTime.Grant(WorkPriority.High, SpareTime.Loading ? LoadingMs : PlayMs, false);
            Clock.Restart();
            int placed = 0;

            // at least one room in every frame, so it always ends
            while (Waiting.Count > 0 && (placed == 0 || Clock.Elapsed.TotalMilliseconds < budget))
            {
                Next();
                placed++;
            }

            SpareTime.Spend(Clock.Elapsed.TotalMilliseconds);
            LoadingFeature.Dungeons.Counter.Count(true);
        }

        if (RuleLog.Due("RoomsByTime.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RoomsByTime.Round", RuleLog.DetailSeconds,
                $"RoomsByTime.Round: at {now:0}s, {Waiting.Count} dungeon(s)");
        }
    }

    /// <summary>The feature is switched off or the world ends: nothing stays half done.</summary>
    internal static void Finish()
    {
        ModLog.Verbose($"RoomsByTime.Finish: {Waiting.Count} dungeon(s)");
        if (ZNetScene.instance == null)
        {
            Waiting.Clear();
        }

        while (Waiting.Count > 0)
        {
            Next();
        }
    }

    private static void Next()
    {
        (DungeonGenerator dungeon, int next) = Waiting.First.Value;
        Waiting.RemoveFirst();

        // the player may have left in the meantime; the game gives the models back then
        Array rooms = dungeon == null ? null : RoomsOf(dungeon);
        bool more = rooms != null && next < rooms.Length;
        if (more)
        {
            Waiting.AddFirst((dungeon, next + 1));
            PlaceOne(dungeon, rooms.GetValue(next));
        }
        else if (dungeon != null)
        {
            SnapToGround.SnappAll();
            Rooms.SetValue(dungeon, null);
            Release(dungeon);
        }
        else
        {
            // gone
        }

        if (RuleLog.Due("RoomsByTime.Next", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RoomsByTime.Next", RuleLog.DetailSeconds,
                $"RoomsByTime.Next: room {next} of {rooms?.Length}, more={more}");
        }
    }

    private static Array RoomsOf(DungeonGenerator dungeon)
    {
        if (RuleLog.Due("RoomsByTime.RoomsOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RoomsByTime.RoomsOf", RuleLog.DetailSeconds, $"RoomsByTime.RoomsOf: rooms of " +
                                                                        $"{dungeon.name}");
        }

        return (Array)Rooms.GetValue(dungeon);
    }

    // one broken room does not take the others with it
    private static void PlaceOne(DungeonGenerator dungeon, object room)
    {
        try
        {
            Place.Invoke(dungeon, new[]
            {
                Model.GetValue(room), Spot.GetValue(room), Turn.GetValue(room), null, ZoneSystem.SpawnMode.Client
            });
        }
        catch (Exception ex)
        {
            ModLog.Warn($"A room of {dungeon.name} at {Spot.GetValue(room)} is missing - {ex.GetType().FullName}: " +
                        $"{(ex.InnerException ?? ex).Message}");
        }

        if (RuleLog.Due("RoomsByTime.PlaceOne", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RoomsByTime.PlaceOne", RuleLog.DetailSeconds,
                $"RoomsByTime.PlaceOne: {dungeon.name} at {Spot.GetValue(room)}");
        }
    }
}
