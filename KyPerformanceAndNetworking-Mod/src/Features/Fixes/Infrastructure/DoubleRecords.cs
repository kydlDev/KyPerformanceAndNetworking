// DoubleRecords.cs - A saved world that holds one object number twice can be loaded (FIX-34).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

/// <summary>
///     A saved world that holds one object number twice can be loaded (FIX-34). The game throws an error at the second
///     one, and the whole world does not open. Here the later one stays, the earlier one is taken out after loading.
/// </summary>
internal static class DoubleRecords
{
    private static readonly MethodInfo GameAdd =
        AccessTools.Method(typeof(Dictionary<ZDOID, ZDO>), nameof(Dictionary<ZDOID, ZDO>.Add));

    private static readonly Action<ZDOMan, ZDO, ZoneSystem.SectorIndex> TakeOut =
        AccessTools.MethodDelegate<Action<ZDOMan, ZDO, ZoneSystem.SectorIndex>>(
            AccessTools.Method(typeof(ZDOMan), "RemoveFromSector"));

    private static readonly List<ZDO> Earlier = new();

    /// <summary>Stands where the game puts a loaded object into its list.</summary>
    internal static void Add(Dictionary<ZDOID, ZDO> all, ZDOID number, ZDO record)
    {
        if (all.TryGetValue(number, out ZDO before))
        {
            Earlier.Add(before);
            ModLog.Verbose($"DoubleRecords.Add: {number} is there twice, kind {record.GetPrefab()}");
        }

        all[number] = record;
        WorldFixes.Doubles.Counter.Count(before != null);
    }

    /// <summary>The world is loaded. Returns how many had to be taken out.</summary>
    internal static int Tidy(ZDOMan man)
    {
        foreach (ZDO record in Earlier)
        {
            TakeOut(man, record, record.GetSectorIndex());
        }

        int count = Earlier.Count;
        if (count > 0)
        {
            ModLog.Warn($"FIX-34: {count} object(s) were in the saved world twice. The later one of each was kept.");
        }

        Earlier.Clear();
        return RuleLog.Decision("DoubleRecords.Tidy", count);
    }

    /// <summary>Expected outcome: an error when this version of the game loads in another way.</summary>
    internal static List<CodeInstruction> Replace(IEnumerable<CodeInstruction> instructions, string method)
    {
        var code = instructions.ToList();
        var places = code.Where(one => one.Calls(GameAdd)).ToList();
        if (places.Count == 0)
        {
            throw new InvalidOperationException($"{method}: no place found where objects are added");
        }

        places.ForEach(one =>
        {
            one.opcode = OpCodes.Call;
            one.operand = AccessTools.Method(typeof(DoubleRecords), nameof(Add));
        });
        ModLog.Verbose($"DoubleRecords.Replace: {method}, {places.Count} place(s)");
        return code;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"DoubleRecords.Forget: {Earlier.Count} left");
        Earlier.Clear();
    }
}
