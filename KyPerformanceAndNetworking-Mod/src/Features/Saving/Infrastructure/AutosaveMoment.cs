// AutosaveMoment.cs - The automatic save of a host waits for a calm moment (SAV-05).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Saving.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Saving.Infrastructure;

/// <summary>
///     The automatic save of a host waits for a calm moment (SAV-05), three minutes at most. A dedicated server saves
///     at its time: nobody looks at its picture.
/// </summary>
internal static class AutosaveMoment
{
    private const float Moves = 0.2f;

    private static readonly AccessTools.FieldRef<MusicMan, float> FightTime =
        AccessTools.FieldRefAccess<MusicMan, float>("m_combatTimer");

    private static float _dueSince = -1f;
    private static float _movedAt;

    /// <summary>Expected outcome: true while the save must wait.</summary>
    internal static bool Waits(Game game, float dt)
    {
        Player player = Player.m_localPlayer;
        bool host = ZNet.instance != null && ZNet.instance.IsServer() && !ZNet.instance.IsDedicated();
        bool due = host && player != null && game.m_saveTimer + dt > Game.m_saveInterval;
        bool waits = false;
        if (due)
        {
            _dueSince = _dueSince < 0f ? Time.time : _dueSince;
            waits = !IsCalm(player);
        }

        if (!waits)
        {
            _dueSince = -1f;
        }

        if (RuleLog.Due("AutosaveMoment.Waits", RuleLog.DetailSeconds))
        {
            RuleLog.Every("AutosaveMoment.Waits", RuleLog.DetailSeconds, $"AutosaveMoment.Waits: due={due}, returns " +
                                                                         $"{waits}");
        }

        return waits;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"AutosaveMoment.Forget: due since {_dueSince:0}s");
        _dueSince = -1f;
    }

    private static bool IsCalm(Player player)
    {
        if (player.GetVelocity().magnitude > Moves || player.GetStandingOnShip() != null)
        {
            _movedAt = Time.time;
        }

        bool fight = player.IsTargeted() || (MusicMan.instance != null && FightTime(MusicMan.instance) > 0f);
        bool window = Menu.IsVisible() || Minimap.IsOpen() || InventoryGui.IsVisible();
        bool busyHands = window || (player.IsAttached() && !player.IsAttachedToShip());
        bool calm = CalmMoment.Saves(Time.time - _dueSince, fight, busyHands, Time.time - _movedAt);
        if (RuleLog.Due("AutosaveMoment.IsCalm", RuleLog.DetailSeconds))
        {
            RuleLog.Every("AutosaveMoment.IsCalm", RuleLog.DetailSeconds, $"AutosaveMoment.IsCalm: returns {calm}");
        }

        return calm;
    }
}
