// SlowFires.cs - A burning fire tells its fuel every half minute instead of every two seconds (NET-07).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>A burning fire tells its fuel every half minute instead of every two seconds (NET-07).</summary>
internal static class SlowFires
{
    // so many fires are far more than any base has; then it begins anew
    private const int Most = 20000;

    private static readonly Action<Fireplace> ShowState =
        AccessTools.MethodDelegate<Action<Fireplace>>(AccessTools.Method(typeof(Fireplace), "UpdateState"));

    // by number: a list of the fires themselves kept the houses around them in memory (SAV-16)
    private static readonly Dictionary<int, SlowBurn> Fires = new();

    /// <summary>The game looks at a fire. Expected outcome: true when it may store the fuel now.</summary>
    internal static bool Stores(Fireplace fire, ZNetView view)
    {
        bool stores = true;
        if (view.IsValid() && view.IsOwner() && fire.m_secPerFuel > 0f)
        {
            ZDO record = view.GetZDO();
            long now = ZNet.instance.GetTime().Ticks;
            long storedAt = record.GetLong(ZDOVars.s_lastTime, now);
            double stored = Math.Max(0d, TimeSpan.FromTicks(now - storedAt).TotalSeconds);
            bool burns = fire.IsBurning() && !fire.m_infiniteFuel && record.GetInt(ZDOVars.s_state, 1) == 1;
            float fuel = record.GetFloat(ZDOVars.s_fuel);
            SlowBurn burn = BurnOf(fire);
            SlowBurnStep step = burn.Look(now, burns, stored, fuel, fire.m_secPerFuel);
            if (step == SlowBurnStep.Settle)
            {
                Settle(record, burn, fuel, fire.m_secPerFuel);
            }

            stores = step != SlowBurnStep.Wait;
            NetworkingFeature.Fires.Counter.Count(stores);
        }

        if (!stores)
        {
            // the rest of the game's method: flames and wood look right
            ShowState(fire);
        }

        if (RuleLog.Due("SlowFires.Stores", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SlowFires.Stores", RuleLog.DetailSeconds, $"SlowFires.Stores: {fire.name}, returns " +
                                                                     $"{stores}");
        }

        return stores;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"SlowFires.Forget: stored every {SlowBurn.StoreSeconds:0}s");
        Fires.Clear();
    }

    private static SlowBurn BurnOf(Fireplace fire)
    {
        int number = fire.GetInstanceID();
        if (!Fires.TryGetValue(number, out SlowBurn burn))
        {
            if (Fires.Count >= Most)
            {
                Fires.Clear();
            }

            burn = new SlowBurn();
            Fires[number] = burn;
        }

        if (RuleLog.Due("SlowFires.BurnOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SlowFires.BurnOf", RuleLog.DetailSeconds, $"SlowFires.BurnOf: {Fires.Count} fire(s) known");
        }

        return burn;
    }

    // until the look before it burned or not as it did then; the game counts all of the time as it is now
    private static void Settle(ZDO record, SlowBurn burn, float fuel, float secondsPerFuel)
    {
        long from = record.GetLong(ZDOVars.s_lastTime, burn.BeforeAt);
        double seconds = Math.Max(0d, TimeSpan.FromTicks(burn.BeforeAt - from).TotalSeconds);
        if (burn.Before)
        {
            record.Set(ZDOVars.s_fuel, Mathf.Max(0f, fuel - (float)(seconds / secondsPerFuel)));
        }

        record.Set(ZDOVars.s_lastTime, Math.Max(from, burn.BeforeAt));
        ModLog.Verbose($"SlowFires.Settle: burned before={burn.Before}, {seconds:0.0}s, fuel was {fuel:0.000}");
    }
}
