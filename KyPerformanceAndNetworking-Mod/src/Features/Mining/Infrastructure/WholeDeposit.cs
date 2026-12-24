// WholeDeposit.cs - A swing with the key held mines the whole deposit (EXT-02). A change of the gameplay, off by
// default.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;
using KyPerformanceAndNetworking.Features.Mining.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Mining.Infrastructure;

/// <summary>
///     A swing with the key held mines the whole deposit (EXT-02): from the place of the hit outwards, part after part.
///     Every part costs the wear and gives the skill of the swings it would have taken by hand, and it ends when the
///     pickaxe breaks. Parts that nothing holds any more fall by themselves and cost nothing, as in the game, so for a
///     vein that was dug free the key changes nothing. When another player's PC takes care of the deposit, it gets
///     ordinary hits, spread over time.
/// </summary>
internal static class WholeDeposit
{
    private const double FrameMs = 3d;
    private const float MessageEvery = 0.05f;
    private const float Reach = 40f;

    // until another player's PC has told which parts fell after the first one broke
    private const float FirstAnswer = 1f;

    // so that rounding never leaves a part with a last bit of health
    private const float Margin = 1.01f;

    private static readonly AccessTools.FieldRef<MineRock5, ZNetView> View =
        AccessTools.FieldRefAccess<MineRock5, ZNetView>("m_nview");

    private static readonly FieldInfo All = AccessTools.Field(typeof(MineRock5), "m_hitAreas");
    private static readonly Type Part = AccessTools.Inner(typeof(MineRock5), "HitArea");
    private static readonly FieldInfo Health = AccessTools.Field(Part, "m_health");
    private static readonly FieldInfo Solid = AccessTools.Field(Part, "m_collider");

    private static readonly Action<MineRock5> ReadHealth =
        AccessTools.MethodDelegate<Action<MineRock5>>(AccessTools.Method(typeof(MineRock5), "LoadHealth"));

    private static readonly Dictionary<MineRock5, (HitData Hit, int Parts)> Swings = new();
    private static readonly List<DepositJob> Jobs = new();
    private static readonly Stopwatch Clock = new();

    /// <summary>A part breaks for this feature right now: its ore goes onto the pile.</summary>
    internal static bool Breaking { get; private set; }

    /// <summary>Somebody hits a deposit on this PC. Only the player's own pickaxe with the key held counts.</summary>
    internal static void Seen(MineRock5 deposit, HitData hit)
    {
        bool counts = !Breaking && hit.m_hitCollider != null && hit.m_radius <= 0f && hit.m_damage.m_pickaxe > 0f &&
                      Player.m_localPlayer != null && hit.m_attacker == Player.m_localPlayer.GetZDOID() &&
                      ServerChoice.Allows && ModSettings.WholeDepositKey.Held();
        if (counts)
        {
            int parts = Swings.TryGetValue(deposit, out (HitData Hit, int Parts) known) ? known.Parts : 0;
            Swings[deposit] = (hit.Clone(), parts + 1);
        }

        ModLog.Verbose($"WholeDeposit.Seen: {deposit.name}, counts={counts}");
    }

    internal static void Round(float now)
    {
        // at the end of the frame of the swing: all its hits are known, and the game has counted its wear and skill
        foreach (KeyValuePair<MineRock5, (HitData Hit, int Parts)> swing in Swings.Where(one => one.Key != null)
                     .ToList())
        {
            Begin(swing.Key, swing.Value.Hit, swing.Value.Parts);
        }

        Swings.Clear();
        if (Jobs.Count > 0)
        {
            double budget = SpareTime.Grant(WorkPriority.Medium, FrameMs, false);
            Clock.Restart();
            foreach (DepositJob job in Jobs.ToList())
            {
                Work(job, now, budget);
            }

            SpareTime.Spend(Clock.Elapsed.TotalMilliseconds);
        }

        if (RuleLog.Due("WholeDeposit.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WholeDeposit.Round", RuleLog.DetailSeconds, $"WholeDeposit.Round: at {now:0}s, " +
                $"{Jobs.Count} deposit(s)");
        }
    }

    /// <summary>The feature is switched off or the world ends: the rest of the deposit stays.</summary>
    internal static void Forget()
    {
        ModLog.Verbose($"WholeDeposit.Forget: {Jobs.Count} deposit(s)");
        Swings.Clear();
        Jobs.Clear();
        Breaking = false;
    }

    private static void Begin(MineRock5 deposit, HitData hit, int partsPerSwing)
    {
        HitData tried = hit.Clone();
        tried.ApplyResistance(deposit.m_damageModifiers, out HitData.DamageModifier _);
        float damage = tried.GetTotalDamage();
        ItemDrop.ItemData tool = Player.m_localPlayer == null ? null : Player.m_localPlayer.GetCurrentWeapon();
        bool begins = tool != null && damage > 0f && hit.CheckToolTier(deposit.m_minToolTier) &&
                      IsThere(deposit) && Jobs.All(job => job.Deposit != deposit);
        if (begins)
        {
            ReadHealth(deposit);
            var parts = (IList)All.GetValue(deposit);
            IEnumerable<int> left = Enumerable.Range(0, parts.Count).Where(i => (float)Health.GetValue(parts[i]) > 0f)
                .OrderBy(i => Vector3.Distance(MiddleOf(parts[i]), hit.m_point));
            Jobs.Add(new DepositJob(deposit, hit, damage, left, partsPerSwing, tool));
        }

        GameplayFeature.Deposit.Counter.Count(begins);
        ModLog.Verbose($"WholeDeposit.Begin: {deposit.name}, begins={begins}, {damage:0.0} damage, {partsPerSwing} " +
                       $"part(s) per swing");
    }

    private static void Work(DepositJob job, float now, double budget)
    {
        int broken = 0;

        // what falls by itself is free, as in the game: after every broken part the deposit looks first what still
        // holds
        while (GoesOn(job) && !DepositFalls.IsBusy(job.Deposit) && (IsOwn(job.Deposit)
                   ? broken == 0 || Clock.Elapsed.TotalMilliseconds < budget
                   : now >= job.NextMessage))
        {
            job.NextMessage = now + (job.Begun ? MessageEvery : FirstAnswer);
            job.Begun = true;
            BreakNext(job);
            broken++;
        }

        if (broken > 0)
        {
            OrePile.PutDown(job.Hit.m_point, Player.m_localPlayer.GetInventory().CheatedDamagingItemEquipped());
        }

        if (!GoesOn(job))
        {
            Jobs.Remove(job);
        }

        if (RuleLog.Due("WholeDeposit.Work", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WholeDeposit.Work", RuleLog.DetailSeconds, $"WholeDeposit.Work: {broken} part(s) now, " +
                $"{job.Parts.Count} left");
        }
    }

    // the pickaxe is whole, the player is there and alive, and something is left
    private static bool GoesOn(DepositJob job)
    {
        Player player = Player.m_localPlayer;
        bool goesOn = job.Parts.Count > 0 && IsThere(job.Deposit) && player != null && !player.IsDead() &&
                      (!job.Tool.m_shared.m_useDurability || job.Tool.m_durability > 0f) &&
                      Vector3.Distance(player.transform.position, job.Hit.m_point) < Reach;
        if (RuleLog.Due("WholeDeposit.GoesOn", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WholeDeposit.GoesOn", RuleLog.DetailSeconds, $"WholeDeposit.GoesOn: {job.Parts.Count} " +
                $"part(s) left, returns {goesOn}");
        }

        return goesOn;
    }

    private static void BreakNext(DepositJob job)
    {
        int index = job.Parts.Dequeue();
        object part = ((IList)All.GetValue(job.Deposit))[index];

        // zero for a part that fell in the meantime, because nothing held it any more: it costs nothing
        int hits = SwingToll.HitsFor((float)Health.GetValue(part), job.Damage);
        if (hits > 0)
        {
            HitData hit = job.Hit.Clone();
            hit.m_damage.Modify(hits * Margin);
            hit.m_point = MiddleOf(part);
            Send(job.Deposit, hit, index);
            job.Pay(hits);
            if (job.Parts.Count == 0)
            {
                job.PayRest();
            }
        }

        ModLog.Verbose($"WholeDeposit.BreakNext: part {index}, {hits} hit(s), {job.Parts.Count} left");
    }

    // the game's own message to whoever takes care of the deposit; on this PC it runs at once
    private static void Send(MineRock5 deposit, HitData hit, int index)
    {
        Breaking = IsOwn(deposit);
        try
        {
            View(deposit).InvokeRPC("RPC_Damage", hit, index);
        }
        finally
        {
            Breaking = false;
        }

        ModLog.Verbose($"WholeDeposit.Send: {deposit.name} part {index}");
    }

    private static bool IsThere(MineRock5 deposit) =>
        deposit != null && View(deposit) != null && View(deposit).IsValid();

    private static bool IsOwn(MineRock5 deposit) => View(deposit).IsOwner();

    private static Vector3 MiddleOf(object part) => ((Collider)Solid.GetValue(part)).bounds.center;
}
