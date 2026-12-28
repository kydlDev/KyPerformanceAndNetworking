// MissingMods.cs - Objects of a mod that is missing stay in the world (SAV-06).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Features.Saving.Infrastructure;

/// <summary>
///     Objects of a mod that is missing stay in the world (SAV-06). When the server walks past an object whose mod is
///     not there, because it failed to start or was forgotten after an update, the game deletes it for good: chests
///     with their content, whole buildings. Here it stays, unseen, until the mod is back.
/// </summary>
internal static class MissingMods
{
    private const int MostShown = 20;
    private static readonly Dictionary<int, int> Kept = new();

    /// <summary>Before the game creates what is near. Expected outcome: it does not see what it would delete.</summary>
    internal static int TakeOut(ZNetScene scene, List<ZDO> records)
    {
        // zero means that the object was never finished: the game may clean that up
        int before = records.Count;
        records.RemoveAll(record => !record.Created && record.GetPrefab() != 0 &&
                                    !scene.HasPrefab(record.GetPrefab()) &&
                                    Note(record.GetPrefab()));
        int kept = before - records.Count;
        MissingModsFeature.Kept.Counter.Count(kept > 0);
        if (RuleLog.Due("MissingMods.TakeOut", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MissingMods.TakeOut", RuleLog.DetailSeconds, $"MissingMods.TakeOut: {kept} of {before} " +
                                                                        $"kept, {Kept.Count} kind(s)");
        }

        return kept;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"MissingMods.Forget: {string.Join(", ", Kept.Keys.Take(MostShown))}");
        Kept.Clear();
    }

    // each kind is told once; its name is only known to the missing mod
    private static bool Note(int prefab)
    {
        bool known = Kept.TryGetValue(prefab, out int times);
        Kept[prefab] = times + 1;
        if (!known)
        {
            ModLog.Warn($"This world has objects of a mod that is missing (kind {prefab}). They are kept. Switch off " +
                        $"\"Keep Objects Of Missing Mods\" if you removed the mod for good.");
        }

        if (RuleLog.Due("MissingMods.Note", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MissingMods.Note", RuleLog.DetailSeconds, $"MissingMods.Note: kind {prefab}, known={known}");
        }

        return Kept.ContainsKey(prefab);
    }
}
