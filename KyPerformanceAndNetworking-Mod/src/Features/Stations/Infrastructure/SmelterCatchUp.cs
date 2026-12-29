// SmelterCatchUp.cs - A smelter that was out of reach makes up for the time in one go, an idle one rests (SIM-17).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Stations.Domain;

namespace KyPerformanceAndNetworking.Features.Stations.Infrastructure;

/// <summary>
///     A smelter that was out of reach makes up for the time in one go (SIM-17). The game writes its record up to 3600
///     times in one frame, for each smelter of a base. What it produces is the same.
/// </summary>
internal static class SmelterCatchUp
{
    // the game's own way is as good for a second or two
    private const float WorthIt = 3f;
    private const float LongestSeconds = 3600f;

    private static readonly AccessTools.FieldRef<Smelter, ZNetView> View =
        AccessTools.FieldRefAccess<Smelter, ZNetView>("m_nview");

    private static readonly AccessTools.FieldRef<Smelter, bool> HaveRoof =
        AccessTools.FieldRefAccess<Smelter, bool>("m_haveRoof");

    private static readonly AccessTools.FieldRef<Smelter, bool> BlockedSmoke =
        AccessTools.FieldRefAccess<Smelter, bool>("m_blockedSmoke");

    private static readonly Action<Smelter> UpdateRoof = Call("UpdateRoof");
    private static readonly Action<Smelter> UpdateSmoke = Call("UpdateSmoke");
    private static readonly Action<Smelter> UpdateState = Call("UpdateState");
    private static readonly Action<Smelter> RemoveOneOre = Call("RemoveOneOre");
    private static readonly Action<Smelter> SpawnProcessed = Call("SpawnProcessed");

    private static readonly Func<Smelter, double> TakeDeltaTime =
        AccessTools.MethodDelegate<Func<Smelter, double>>(AccessTools.Method(typeof(Smelter), "GetDeltaTime"));

    private static readonly Func<Smelter, string> QueuedOre =
        AccessTools.MethodDelegate<Func<Smelter, string>>(AccessTools.Method(typeof(Smelter), "GetQueuedOre"));

    private static readonly Action<Smelter, string> QueueProcessed =
        AccessTools.MethodDelegate<Action<Smelter, string>>(AccessTools.Method(typeof(Smelter), "QueueProcessed"));

    private static ZDO OwnRecord(ZNetView view)
    {
        bool own = view && view.IsValid() && view.IsOwner();
        return RuleLog.Decision("SmelterCatchUp.OwnRecord", own ? view.GetZDO() : null);
    }

    /// <summary>Expected outcome: true when the time was made up here; false leaves the smelter to the game.</summary>
    internal static bool TryRun(Smelter smelter)
    {
        ZDO record = OwnRecord(View(smelter));
        bool rests = record != null && Rests(smelter, record);
        bool behind = record != null && !rests && Behind(record) >= WorthIt;
        if (rests)
        {
            Look(smelter);
        }
        else if (behind)
        {
            Run(smelter, record);
        }
        else
        {
            // the game's own way
        }

        StationsFeature.CatchUp.Counter.Count(behind || rests);
        if (RuleLog.Due("SmelterCatchUp.TryRun", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SmelterCatchUp.TryRun", RuleLog.DetailSeconds,
                $"SmelterCatchUp.TryRun: {smelter.name}, own={record != null}, behind={behind}, rests={rests}");
        }

        return behind || rests;
    }

    // nothing to burn or nothing to melt: whatever time passes changes nothing
    private static bool Rests(Smelter smelter, ZDO record)
    {
        bool idle = (smelter.m_maxFuel > 0 && record.GetFloat(ZDOVars.s_fuel) <= 0f) ||
                    (smelter.m_maxOre > 0 && record.GetInt(ZDOVars.s_queued) == 0);
        if (idle)
        {
            IdleTimes.Note(record);
        }
        else
        {
            IdleTimes.End(record);
        }

        bool far = Player.GetClosestPlayer(smelter.transform.position, VisitRules.Near) == null;
        bool rests = VisitRules.Rests(IdleTimes.Since(record, ZDOVars.s_startTime), idle, far);
        if (RuleLog.Due("SmelterCatchUp.Rests", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SmelterCatchUp.Rests", RuleLog.DetailSeconds,
                $"SmelterCatchUp.Rests: {smelter.name}, idle={idle}, far={far}, returns {rests}");
        }

        return rests;
    }

    private static void Look(Smelter smelter)
    {
        UpdateRoof(smelter);
        UpdateSmoke(smelter);
        UpdateState(smelter);
        if (RuleLog.Due("SmelterCatchUp.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SmelterCatchUp.Look", RuleLog.DetailSeconds, $"SmelterCatchUp.Look: {smelter.name}");
        }
    }

    private static Action<Smelter> Call(string method)
    {
        Action<Smelter> call = AccessTools.MethodDelegate<Action<Smelter>>(AccessTools.Method(typeof(Smelter), method));
        ModLog.Verbose($"SmelterCatchUp.Call: {method}, found={call != null}");
        return call;
    }

    private static float Behind(ZDO record)
    {
        long now = ZNet.instance.GetTime().Ticks;
        double since = TimeSpan.FromTicks(now - record.GetLong(ZDOVars.s_startTime, now)).TotalSeconds;
        float behind = record.GetFloat(ZDOVars.s_accTime) + (float)since;
        if (RuleLog.Due("SmelterCatchUp.Behind", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SmelterCatchUp.Behind", RuleLog.DetailSeconds, $"SmelterCatchUp.Behind: {behind:0.0}s");
        }

        return behind;
    }

    // the order of the game's own method
    private static void Run(Smelter smelter, ZDO record)
    {
        Look(smelter);
        double since = TakeDeltaTime(smelter);
        float time = Math.Min(LongestSeconds, record.GetFloat(ZDOVars.s_accTime) + (float)since);
        int seconds = (int)time;
        bool possible = smelter.m_secPerProduct > 0f && !BlockedSmoke(smelter) &&
                        (!smelter.m_requiresRoof || HaveRoof(smelter));
        int products = possible ? Produce(smelter, record, seconds) : 0;
        if (QueuedOre(smelter).Length == 0 ||
            (smelter.m_maxFuel > 0 && record.GetFloat(ZDOVars.s_fuel) <= 0f))
        {
            SpawnProcessed(smelter);
        }

        record.Set(ZDOVars.s_accTime, time - seconds);
        ModLog.Verbose($"SmelterCatchUp.Run: {smelter.name}, {seconds}s made up, {products} product(s)");
    }

    private static int Produce(Smelter smelter, ZDO record, int seconds)
    {
        float power = smelter.m_windmill ? smelter.m_windmill.GetPowerOutput() : 1f;
        float fuel = record.GetFloat(ZDOVars.s_fuel);
        float progress = record.GetFloat(ZDOVars.s_bakeTimer);
        var work = new StationCatchUp(smelter.m_maxFuel, smelter.m_fuelPerProduct, smelter.m_secPerProduct, power)
        {
            Fuel = fuel,
            Progress = progress
        };
        int products = 0;
        string ore = QueuedOre(smelter);
        while (seconds > 0 && (smelter.m_maxOre == 0 || ore.Length > 0))
        {
            seconds -= work.Run(seconds);
            if (work.Finished)
            {
                Store(record, work, ref fuel, ref progress);
                RemoveOneOre(smelter);
                QueueProcessed(smelter, ore);
                ore = QueuedOre(smelter);
                products++;
            }
        }

        Store(record, work, ref fuel, ref progress);
        ModLog.Verbose($"SmelterCatchUp.Produce: {smelter.name}, {products} product(s), fuel={fuel:0.00}");
        return products;
    }

    // only what is different is written, so an idle smelter's record stays as it is
    private static void Store(ZDO record, StationCatchUp work, ref float fuel, ref float progress)
    {
        if (!Exactly.Same(work.Fuel, fuel))
        {
            fuel = work.Fuel;
            record.Set(ZDOVars.s_fuel, fuel);
        }

        if (!Exactly.Same(work.Progress, progress))
        {
            progress = work.Progress;
            record.Set(ZDOVars.s_bakeTimer, progress);
        }

        ModLog.Verbose($"SmelterCatchUp.Store: fuel={fuel:0.00}, progress={progress:0.0}s");
    }
}
