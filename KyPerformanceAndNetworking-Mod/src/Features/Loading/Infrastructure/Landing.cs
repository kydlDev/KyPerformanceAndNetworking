// Landing.cs - Nobody falls through a floor that comes a moment after the loading screen (STR-37).

using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     Nobody falls through a floor that comes a moment after the loading screen (STR-37). For ten seconds the player
///     of this PC is put back to where the screen left him when he sinks straight down, nothing is below him, and
///     something near may still come. Whoever walks, swims, flies, sits or stands on the ground is left alone.
/// </summary>
internal static class Landing
{
    private static Vector3 _place;
    private static double _since = double.NegativeInfinity;
    private static bool _floor;
    private static bool _wasLoading;
    private static int _held;

    internal static void Round(float now)
    {
        Player player = Player.m_localPlayer;
        bool loading = SpareTime.Loading || player == null || player.IsTeleporting();
        if (_wasLoading && !loading)
        {
            Begin(player.transform.position, now);
        }

        _wasLoading = loading;
        if (!loading && _floor)
        {
            Look(player, now);
        }

        if (RuleLog.Due("Landing.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Landing.Round", RuleLog.DetailSeconds, $"Landing.Round: loading={loading}, " +
                                                                  $"floor={_floor}, held {_held} time(s)");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"Landing.Forget: held {_held} time(s)");
        _since = double.NegativeInfinity;
        _floor = false;
        _wasLoading = false;
        _held = 0;
    }

    private static void Begin(Vector3 place, float now)
    {
        bool ground = ZoneSystem.instance.GetGroundHeight(place, out float height);
        _place = place;
        _since = now;
        _held = 0;
        _floor = ground && !Arrival.FloorGivenUp &&
                 FloorRules.IsOnFloor(place.y, height, ZoneSystem.instance.m_waterLevel);
        ModLog.Verbose($"Landing.Begin: {place}, ground at {height:0.0}, floor={_floor}");
    }

    private static void Look(Player player, float now)
    {
        Vector3 at = player.transform.position;
        var aside = new Vector2(at.x - _place.x, at.z - _place.z);
        double seconds = now - _since;
        bool back = !IsBusy(player) &&
                    FloorRules.PutsBack(seconds, Arrival.MayStillCome, _place.y - at.y, aside.magnitude) &&
                    FloorProbe.Misses(_place);
        if (back)
        {
            PutBack(player);
        }

        // later it is the game's again
        _floor = seconds < FloorRules.HoldSeconds;
        if (RuleLog.Due("Landing.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Landing.Look", RuleLog.DetailSeconds, $"Landing.Look: {seconds:0.0}s after the screen, " +
                                                                 $"back={back}");
        }
    }

    private static bool IsBusy(Player player)
    {
        bool busy = player.IsDead() || player.IsOnGround() || player.IsSwimming() || player.IsAttached();
        return RuleLog.Decision("Landing.IsBusy", busy || player.InIntro() || player.IsDebugFlying());
    }

    private static void PutBack(Player player)
    {
        if (_held == 0)
        {
            ModLog.Info($"The floor at {_place} is not there yet, you are held up until it comes.");
        }

        _held++;
        player.transform.position = _place;
        if (player.TryGetComponent(out Rigidbody body))
        {
            body.position = _place;
            body.linearVelocity = Vector3.zero;
        }

        if (RuleLog.Due("Landing.PutBack", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Landing.PutBack", RuleLog.DetailSeconds, $"Landing.PutBack: {_held} time(s)");
        }
    }
}
