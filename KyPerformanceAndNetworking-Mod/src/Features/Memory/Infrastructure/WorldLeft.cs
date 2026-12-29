// WorldLeft.cs - What the game keeps of a world that was left is let go (SAV-08).

using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Features.Memory.Infrastructure;

/// <summary>
///     What the game keeps of a world that was left is let go (SAV-08): the empty records of all its objects, and the
///     ground that was ordered for it.
/// </summary>
internal static class WorldLeft
{
    private static readonly AccessTools.FieldRef<Stack<ZDO>> EmptyRecords =
        AccessTools.StaticFieldRefAccess<Stack<ZDO>>(AccessTools.Field(typeof(ZDOPool), "s_free"));

    private static readonly FieldInfo Ordered = AccessTools.Field(typeof(HeightmapBuilder), "m_toBuild");
    private static readonly FieldInfo Finished = AccessTools.Field(typeof(HeightmapBuilder), "m_ready");
    private static readonly FieldInfo Lock = AccessTools.Field(typeof(HeightmapBuilder), "m_lock");

    /// <summary>All records of the world were handed back.</summary>
    internal static void LetGo()
    {
        Stack<ZDO> records = EmptyRecords();
        int empty = records.Count;
        records.Clear();
        records.TrimExcess();
        HeightmapBuilder builder = HeightmapBuilder.instance;
        object key = builder == null ? null : Lock.GetValue(builder);
        int ground = key == null ? 0 : EmptyGround(key, builder);

        MemoryFeature.Leaving.Counter.Count(true);
        ModLog.Verbose($"WorldLeft.LetGo: {empty} empty record(s), {ground} piece(s) of ground");
    }

    /// <param name="key">The thread that builds takes this lock whenever it touches the lists.</param>
    /// <param name="builder">The one with the lists.</param>
    private static int EmptyGround(object key, HeightmapBuilder builder)
    {
        lock (key)
        {
            // between two of its steps the thread counts on the first ordered piece being there
            int ground = Empty(Ordered.GetValue(builder), 1) + Empty(Finished.GetValue(builder), 0);
            return RuleLog.Decision("WorldLeft.EmptyGround", ground);
        }
    }

    private static int Empty(object list, int keep)
    {
        var items = (IList)list;
        int count = 0;
        while (items.Count > keep)
        {
            items.RemoveAt(items.Count - 1);
            count++;
        }

        ModLog.Verbose($"WorldLeft.Empty: returns {count}, keeps {items.Count}");
        return count;
    }
}
