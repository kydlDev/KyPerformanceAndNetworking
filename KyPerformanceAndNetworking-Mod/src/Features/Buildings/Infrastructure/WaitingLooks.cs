// WaitingLooks.cs - Which models wait for their new look? Known at once, without searching a list (SIM-37).

using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

/// <summary>
///     Which models wait for their new look (SIM-37)? The game searches its whole list for every change, and while a
///     base of the Ashlands loads, each of its thousands of stones changes its look five times.
/// </summary>
internal static class WaitingLooks
{
    private static readonly AccessTools.FieldRef<MaterialMan, object> ListOf =
        AccessTools.FieldRefAccess<MaterialMan, object>("m_containersToUpdate");

    private static readonly HashSet<object> Waiting = new();

    /// <summary>Expected outcome: false, the model waits in the game's list; true when the game must do it.</summary>
    internal static bool GameAdds(MaterialMan looks, object model)
    {
        bool known = ListOf(looks) is IList;
        if (known && Waiting.Add(model))
        {
            ((IList)ListOf(looks)).Add(model);
        }

        if (RuleLog.Due("WaitingLooks.GameAdds", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WaitingLooks.GameAdds", RuleLog.DetailSeconds, $"WaitingLooks.GameAdds: {Waiting.Count} " +
                                                                          $"wait, returns {!known}");
        }

        return !known;
    }

    /// <summary>The game has set the looks of all that waited.</summary>
    internal static void Done(MaterialMan looks)
    {
        if (Waiting.Count > 0 && ListOf(looks) is IList { Count: 0 })
        {
            if (RuleLog.Due("WaitingLooks.Done", RuleLog.DetailSeconds))
            {
                RuleLog.Every("WaitingLooks.Done", RuleLog.DetailSeconds, $"WaitingLooks.Done: {Waiting.Count} set");
            }

            Waiting.Clear();
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"WaitingLooks.Forget: {Waiting.Count} model(s)");
        Waiting.Clear();
    }
}
