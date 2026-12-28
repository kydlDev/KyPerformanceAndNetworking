// WearSpread.cs - Checks the building pieces, a share of them in every frame (SIM-02, OPT-04).

using System.Collections.Generic;
using System.Diagnostics;
using KydlCore.Common;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Buildings.Domain;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

/// <summary>
///     Checks the building pieces, a share of them in every frame (SIM-02). With the roof fix on, a piece learns the
///     real time since its last check; the game gives it the length of one frame, so it looks for a roof only every few
///     minutes (OPT-04).
/// </summary>
internal static class WearSpread
{
    private const int AskClockEvery = 10;
    private static readonly int WearTexture = Shader.PropertyToID("_AshlandsWearTexture");
    private static readonly WearRound Round = new();
    private static readonly Stopwatch Clock = new();
    private static bool _maySleep;

    internal static void Run(WearNTearUpdater updater, float frameSeconds, float now)
    {
        List<WearNTear> pieces = WearNTear.GetAllInstances();
        int share = Round.Share(pieces.Count, frameSeconds);
        bool roofFix = ModSettings.FeatureOn(ModSettings.QuickRoofProtection) && ServerChoice.Allows;
        double budget = share > 0
            ? SpareTime.Grant(WorkPriority.Medium, WearRound.FrameBudgetMs, Round.IsLate(now, pieces.Count))
            : 0d;
        Clock.Restart();
        SleepingPieces.Look();
        _maySleep = SleepingPieces.Works;
        int done = 0;
        bool more = share > 0;
        while (more && pieces.Count > 0)
        {
            Check(pieces[Mathf.Min(Round.Index, pieces.Count - 1)],
                roofFix ? (float)Round.LastRoundSeconds : frameSeconds, now);
            if (Round.Advance(pieces.Count, now))
            {
                Shader.SetGlobalTexture(WearTexture, updater.m_ashlandsWearTexture);
            }

            done++;
            more = done < share && (done % AskClockEvery != 0 ||
                                    WearRound.MayGoOn(done, Clock.Elapsed.TotalMilliseconds, budget));
        }

        SpareTime.Spend(Clock.Elapsed.TotalMilliseconds);
        if (RuleLog.Due("WearSpread.Run", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WearSpread.Run", RuleLog.DetailSeconds,
                $"WearSpread.Run: pieces={pieces.Count}, share={share}, done={done}, " +
                $"took={Clock.Elapsed.TotalMilliseconds:0.00}ms, last round={Round.LastRoundSeconds:0.00}s");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"WearSpread.Forget: was at piece {Round.Index}");
        Round.Clear();
    }

    // a sleeping piece is only asked whether it still sleeps; the others get the same three calls as in the game
    private static void Check(WearNTear piece, float roofSeconds, float now)
    {
        if (HeldBlocks.IsBeside(piece.transform.position))
        {
            // half of what holds it is only a mesh now
            RuleLog.Every("WearSpread.Check.Beside", RuleLog.DetailSeconds, $"WearSpread.Check: {piece.name} waits");
            return;
        }

        float slept = 0f;
        bool sleeps = _maySleep && SleepingPieces.Sleeps(piece, now, out slept);
        BuildingsFeature.Sleep.Counter.Count(!sleeps);
        if (!sleeps || (CheckMode.On && CheckMode.GameRunsToo(BuildingsFeature.Sleep)))
        {
            float before = SleepingPieces.Support(piece);
            CheckAwake(piece, PieceRest.RoofSeconds(roofSeconds, slept, Round.LastRoundSeconds), now);
            if (sleeps)
            {
                BuildingsFeature.Sleep.Compare(Exactly.Same(SleepingPieces.Support(piece), before),
                    $"{piece.name}, support {before:R} -> {SleepingPieces.Support(piece):R} while it slept");
            }

            SleepingPieces.Checked(piece, before, now);
        }

        if (RuleLog.Due("WearSpread.Check.Sleep", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WearSpread.Check.Sleep", RuleLog.DetailSeconds, $"WearSpread.Check: {piece.name}, " +
                                                                           $"sleeps={sleeps}");
        }
    }

    private static void CheckAwake(WearNTear piece, float roofSeconds, float now)
    {
        bool active = piece.enabled;
        if (active)
        {
            piece.UpdateCover(roofSeconds);
        }

        piece.UpdateAshlandsMaterialValues(now);
        if (active)
        {
            piece.UpdateWear(now);
        }

        BuildingsFeature.Round.Counter.Count(active);
        if (RuleLog.Due("WearSpread.Check", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WearSpread.Check", RuleLog.DetailSeconds,
                $"WearSpread.Check: {piece.name}, active={active}, roof time={roofSeconds:0.000}s");
        }
    }
}
