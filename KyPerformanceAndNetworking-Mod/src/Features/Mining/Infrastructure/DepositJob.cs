// DepositJob.cs - One deposit that a player mines as a whole: what is left to do, and what it costs him (EXT-02).

using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Mining.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Mining.Infrastructure;

/// <summary>One deposit that a player mines as a whole: what is left to do, and what it costs him (EXT-02).</summary>
internal sealed class DepositJob
{
    private readonly SwingToll _toll;

    /// <param name="deposit">The deposit.</param>
    /// <param name="hit">The player's own hit, before the deposit's resistances.</param>
    /// <param name="damage">What one hit takes from a part.</param>
    /// <param name="parts">The parts that are left, the nearest first.</param>
    /// <param name="partsPerSwing">How many parts his swing hit.</param>
    /// <param name="tool">His pickaxe.</param>
    internal DepositJob(MineRock5 deposit, HitData hit, float damage, IEnumerable<int> parts, int partsPerSwing,
        ItemDrop.ItemData tool)
    {
        Deposit = deposit;
        Hit = hit;
        Damage = damage;
        Parts = new Queue<int>(parts);
        Tool = tool;
        _toll = new SwingToll(partsPerSwing);
        ModLog.Verbose($"DepositJob: {deposit.name}, {Parts.Count} part(s), {damage:0.0} damage per hit");
    }

    internal MineRock5 Deposit { get; }

    internal HitData Hit { get; }

    internal float Damage { get; }

    internal Queue<int> Parts { get; }

    internal ItemDrop.ItemData Tool { get; }

    /// <summary>Was the first part sent already?</summary>
    internal bool Begun { get; set; }

    /// <summary>When the next message may go to another player who takes care of the deposit.</summary>
    internal float NextMessage { get; set; }

    /// <summary>A part was broken: wear and skill, as for the same swings by hand.</summary>
    internal void Pay(int hits) => Swing(_toll.Pay(hits));

    internal void PayRest() => Swing(_toll.Rest());

    private void Swing(int swings)
    {
        Player player = Player.m_localPlayer;
        ItemDrop.ItemData.SharedData kind = Tool.m_shared;
        bool learns = (kind.m_attack.m_skillHitType & Deposit.GetDestructibleType()) != 0;
        for (int i = 0; i < swings; i++)
        {
            Tool.m_durability -= kind.m_useDurability ? kind.m_useDurabilityDrain * Game.m_durabilityRate : 0f;

            // one after the other: the game loses what is left of a single large step when a level is reached
            if (learns)
            {
                player.RaiseSkill(Hit.m_skill, Hit.m_skillRaiseAmount);
            }
        }

        ModLog.Verbose($"DepositJob.Swing: {swings} swing(s), skill={learns}, tool has {Tool.m_durability:0} left");
    }
}
