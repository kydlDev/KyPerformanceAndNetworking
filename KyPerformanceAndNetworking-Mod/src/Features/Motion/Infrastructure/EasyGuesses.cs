// EasyGuesses.cs - Places that others would guess right are not sent (NET-35).

using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Motion.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Motion.Infrastructure;

/// <summary>Places that others would guess right are not sent on the fast lane (NET-35).</summary>
internal static class EasyGuesses
{
    private const int MostTold = 1000;
    private static readonly Dictionary<ZDOID, (Spot Place, Spot Speed, double Time)> Told = new();

    /// <summary>Has its own switch: NET-35.</summary>
    internal static bool IsOn { get; private set; }

    internal static void Switch(bool on)
    {
        RuleLog.Verbose($"EasyGuesses.Switch: {on}, {Told.Count} place(s)");
        IsOn = on;
        Told.Clear();
    }

    internal static bool IsNews(ZDO record)
    {
        bool news = true;
        if (IsOn)
        {
            Vector3 at = record.GetPosition();
            Vector3 speed = record.GetVec3(ZDOVars.s_velHash, Vector3.zero);
            var place = new Spot(at.x, at.y, at.z);
            double now = Time.unscaledTimeAsDouble;
            news = !Told.TryGetValue(record.m_uid, out (Spot Place, Spot Speed, double Time) last) ||
                   GuessRule.IsNews(last.Place, last.Speed, now - last.Time, place);
            if (news)
            {
                Remember(record.m_uid, place, new Spot(speed.x, speed.y, speed.z), now);
            }

            EasyGuessesFeature.Guesses.Counter.Count(!news);
        }

        return RuleLog.Decision("EasyGuesses.IsNews", news);
    }

    private static void Remember(ZDOID who, Spot place, Spot speed, double now)
    {
        if (Told.Count > MostTold)
        {
            Told.Clear();
        }

        Told[who] = (place, speed, now);
        RuleLog.Decision("EasyGuesses.Remember", Told.Count);
    }
}
