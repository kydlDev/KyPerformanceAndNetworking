// LeftBehind.cs - A player left: what only lived with him goes at once, the search through the world takes its time
// (OWN-11).

using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     A player left: what only lived with him goes at once, the search through the world takes its time (OWN-11). The
///     game looks at every record of the world in the frame in which somebody leaves. Records that are not saved, like
///     his body, are remembered when they come in, so they are found without a search.
/// </summary>
internal static class LeftBehind
{
    private const double FrameMs = 1d;
    private const int AskClockEvery = 256;
    private const int Nothing = -1;

    private static readonly AccessTools.FieldRef<ZDOMan, List<ZDO>[]> Sectors =
        AccessTools.FieldRefAccess<ZDOMan, List<ZDO>[]>("m_objectsBySector");

    private static readonly AccessTools.FieldRef<ZDOMan, Dictionary<ZDOID, ZDO>> Records =
        AccessTools.FieldRefAccess<ZDOMan, Dictionary<ZDOID, ZDO>>("m_objectsByID");

    private static readonly HashSet<ZDOID> Temporary = new();
    private static readonly Stopwatch Clock = new();
    private static int _next = Nothing;

    /// <summary>A record came from another PC.</summary>
    internal static void Remember(ZDO record)
    {
        bool temporary = !record.Persistent && ZNet.instance.IsServer() && Temporary.Add(record.m_uid);
        if (RuleLog.Due("LeftBehind.Remember", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LeftBehind.Remember", RuleLog.DetailSeconds,
                $"LeftBehind.Remember: new={temporary}, {Temporary.Count} known");
        }
    }

    /// <summary>
    ///     Somebody left. Expected outcome: everything he brought along is gone, and the slow search begins.
    /// </summary>
    internal static void Begin(ZDOMan man)
    {
        HashSet<long> here = PlayersHere();
        int gone = 0;
        foreach (ZDOID id in Temporary.ToList())
        {
            ZDO record = man.GetZDO(id);
            if (record == null || Remove(man, record, here))
            {
                Temporary.Remove(id);
                gone++;
            }
        }

        _next = 0;
        OwnershipPass.SomebodyLeft(man);
        ModLog.Verbose($"LeftBehind.Begin: {gone} temporary record(s) gone, {Temporary.Count} stay");
    }

    /// <summary>
    ///     Check mode: the whole search at once, then the game's own look at every record. Expected outcome: it finds
    ///     nothing that ours left.
    /// </summary>
    internal static void Check(ZDOMan man)
    {
        while (_next != Nothing)
        {
            Search(man, double.MaxValue);
        }

        HashSet<long> here = PlayersHere();
        int missed = Records(man).Values.Count(record => IsAbandoned(record, here));
        NetworkingFeature.Leaving.Compare(missed == 0, $"{missed} abandoned record(s) not found");
        ModLog.Verbose($"LeftBehind.Check: {missed} missed");
    }

    /// <summary>The next piece of the search; does nothing when there is none.</summary>
    internal static void Step(ZDOMan man)
    {
        bool searches = _next != Nothing;
        if (searches)
        {
            Search(man, SpareTime.Grant(WorkPriority.Low, FrameMs, false));
        }

        if (RuleLog.Due("LeftBehind.Step", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LeftBehind.Step", RuleLog.DetailSeconds, $"LeftBehind.Step: searches={searches}, at " +
                                                                    $"{_next}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"LeftBehind.Forget: {Temporary.Count} record(s), search at {_next}");
        Temporary.Clear();
        _next = Nothing;
    }

    private static void Search(ZDOMan man, double budget)
    {
        List<ZDO>[] sectors = Sectors(man);
        HashSet<long> here = PlayersHere();
        int found = 0;
        Clock.Restart();
        bool more = true;
        while (more && _next < sectors.Length)
        {
            found += sectors[_next]?.Count(record => Remove(man, record, here)) ?? 0;
            _next++;
            more = _next % AskClockEvery != 0 || Clock.Elapsed.TotalMilliseconds < budget;
        }

        SpareTime.Spend(Clock.Elapsed.TotalMilliseconds);
        NetworkingFeature.Leaving.Counter.Count(found > 0);
        if (_next >= sectors.Length)
        {
            _next = Nothing;
            ModLog.Verbose($"LeftBehind.Search: through the world, {found} more in the last piece");
        }

        if (RuleLog.Due("LeftBehind.Search", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LeftBehind.Search", RuleLog.DetailSeconds,
                $"LeftBehind.Search: at {_next}, found {found}, took {Clock.Elapsed.TotalMilliseconds:0.00}ms");
        }
    }

    // the game's own rule and its own two steps
    private static bool Remove(ZDOMan man, ZDO record, HashSet<long> here)
    {
        bool abandoned = IsAbandoned(record, here);
        if (abandoned)
        {
            record.SetOwner(ZDOMan.GetSessionID());
            man.DestroyZDO(record);
        }

        if (RuleLog.Due("LeftBehind.Remove", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LeftBehind.Remove", RuleLog.DetailSeconds, $"LeftBehind.Remove: returns {abandoned}");
        }

        return abandoned;
    }

    private static bool IsAbandoned(ZDO record, HashSet<long> here)
    {
        bool result = !record.Persistent && (!record.HasOwner() || !here.Contains(record.GetOwner()));
        return RuleLog.Decision("LeftBehind.IsAbandoned", result);
    }

    private static HashSet<long> PlayersHere()
    {
        if (RuleLog.Due("LeftBehind.PlayersHere", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LeftBehind.PlayersHere", RuleLog.DetailSeconds, $"LeftBehind.PlayersHere: " +
                                                                           $"{ZNet.instance.GetPeers().Count} other " +
                                                                           $"player(s)");
        }

        return new HashSet<long>(ZNet.instance.GetPeers().Select(peer => peer.m_uid)) { ZDOMan.GetSessionID() };
    }
}
