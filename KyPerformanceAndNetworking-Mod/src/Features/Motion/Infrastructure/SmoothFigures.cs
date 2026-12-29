// SmoothFigures.cs - Players and creatures of others move evenly, in every frame (MOT-01 to MOT-03, MOT-06).

// kydl:read-only-observer - it draws figures that other players run; it decides nothing about them.

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Motion.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Motion.Infrastructure;

/// <summary>
///     Players and creatures of others move evenly, in every frame (MOT-01 to MOT-03, MOT-06). The game pulls them 50
///     times a second towards a place it guesses up to two seconds ahead, and starts guessing again with every message.
///     Here they are drawn a tenth of a second late, between two places that are known. On ships and in chairs the game
///     goes on as always.
/// </summary>
internal static class SmoothFigures
{
    private const float GoneSeconds = 0.3f;
    private static readonly Dictionary<ZSyncTransform, Figure> Figures = new();
    private static readonly List<ZSyncTransform> Gone = new();
    private static readonly LateActions<Animator> Actions = new();

    /// <summary>Expected outcome: true when the figure is moved here and the game must not.</summary>
    internal static bool Takes(ZSyncTransform thing, ZNetView view, Character who)
    {
        ZDO record = view.GetZDO();
        bool takes = who != null && record.HasOwner() && !SpareTime.Loading &&
                     record.GetConnectionZDOID(ZDOExtraData.ConnectionType.SyncTransform).IsNone();
        if (!takes)
        {
            Figures.Remove(thing);
        }
        else
        {
            if (!Figures.TryGetValue(thing, out Figure figure))
            {
                Figures[thing] = figure = new Figure(view);
            }

            figure.Seen = Time.time;
        }

        if (RuleLog.Due("SmoothFigures.Takes", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SmoothFigures.Takes", RuleLog.DetailSeconds, $"SmoothFigures.Takes: {thing.name}, returns " +
                                                                        $"{takes}");
        }

        return takes;
    }

    /// <summary>
    ///     Somebody else's figure strikes, jumps or stops. Expected outcome: true when that is shown later, together
    ///     with the place where it happened.
    /// </summary>
    internal static bool TryLater(ZSyncAnimation figure, Animator body, string action)
    {
        bool later = figure.TryGetComponent(out ZSyncTransform thing) && Figures.TryGetValue(thing, out Figure known) &&
                     known.IsRunning;
        if (later)
        {
            Actions.Add(body, action, Time.timeAsDouble, Figures[thing].Delay);
        }

        if (RuleLog.Due("SmoothFigures.TryLater", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SmoothFigures.TryLater", RuleLog.DetailSeconds, $"SmoothFigures.TryLater: {figure.name}, " +
                                                                           $"{action}, returns {later}");
        }

        return later;
    }

    internal static void Round(float now)
    {
        Gone.Clear();
        foreach (KeyValuePair<ZSyncTransform, Figure> pair in Figures)
        {
            bool here = pair.Key != null && pair.Value.View.IsValid() && !pair.Value.View.IsOwner() &&
                        now - pair.Value.Seen < GoneSeconds;
            if (here)
            {
                pair.Value.Move(pair.Key.transform);
            }
            else
            {
                Gone.Add(pair.Key);
            }
        }

        Gone.ForEach(thing => Figures.Remove(thing));
        Actions.Do(Time.timeAsDouble, Act);
        MotionFeature.Figures.Counter.Count(Figures.Count > 0);
        if (RuleLog.Due("SmoothFigures.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SmoothFigures.Round", RuleLog.DetailSeconds, $"SmoothFigures.Round: {Figures.Count} " +
                                                                        $"figure(s), {Gone.Count} gone");
        }
    }

    internal static string Text()
    {
        string text = $"{Figures.Count} figure(s) of others, drawn " +
                      $"{Figures.Values.Select(one => one.Delay).DefaultIfEmpty(0d).Average() * 1000d:0} ms late";
        ModLog.Verbose($"SmoothFigures.Text: {text}");
        return text;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"SmoothFigures.Forget: {Figures.Count} figure(s)");
        Figures.Clear();
        Gone.Clear();
        Actions.Do(double.MaxValue, Act);
    }

    private static void Act(Animator body, string action)
    {
        if (body != null)
        {
            body.SetTrigger(action);
        }

        if (RuleLog.Due("SmoothFigures.Act", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SmoothFigures.Act", RuleLog.DetailSeconds, $"SmoothFigures.Act: {action}, {Actions.Count} " +
                                                                      $"wait");
        }
    }

    private sealed class Figure
    {
        private readonly GroundOffset _ground = new();
        private readonly PlayClock _play = new();
        private readonly SenderClock _sender = new();
        private readonly Track<Quaternion> _track = new();
        private Vector3 _place;
        private uint _revision;
        private Vector3 _speed;
        private Quaternion _turn;

        internal Figure(ZNetView view)
        {
            View = view;
            _revision = view.GetZDO().DataRevision - 1u;
            ModLog.Verbose($"SmoothFigures.Figure: {view.name}");
        }

        internal ZNetView View { get; }

        internal float Seen { get; set; }

        internal double Delay => _play.Delay;

        /// <summary>Was it moved here already?</summary>
        internal bool IsRunning => _track.Count > 0;

        internal void Move(Transform body)
        {
            double now = Time.timeAsDouble;
            Read(now);
            float meters = Player.m_localPlayer == null
                ? 0f
                : Vector3.Distance(Player.m_localPlayer.transform.position, body.position);
            double shown = _play.Advance(now, Time.deltaTime, PlayClock.LimitAt(meters));
            (Spot wanted, float speed, Quaternion from, Quaternion to, float share) = _track.At(shown);
            Vector3 drawn = body.position;
            Spot place = Approach.Step(new Spot(drawn.x, drawn.y, drawn.z), wanted, speed, Time.deltaTime,
                Approach.JumpAt(meters));
            var turn = Quaternion.Slerp(from, to, share);
            Vector3 next = new(place.X, place.Y, place.Z);
            if (GroundFollow.IsNeeded(_play.Gap) && _ground.Follows && GroundFollow.TryGround(next, out float ground))
            {
                next.y = _ground.Height(ground);
            }

            if (!next.Equals(drawn) || !turn.Equals(body.rotation))
            {
                body.SetPositionAndRotation(next, turn);
            }

            if (RuleLog.Due("SmoothFigures.Move", RuleLog.DetailSeconds))
            {
                RuleLog.Every("SmoothFigures.Move", RuleLog.DetailSeconds, $"SmoothFigures.Move: {body.name}, " +
                                                                           $"{_play.Delay:0.000}s late, " +
                                                                           $"{Vector3.Distance(next, drawn):0.000}m");
            }
        }

        // other values of the record change too, they are no news about where it is
        private void Read(double now)
        {
            ZDO record = View.GetZDO();
            bool news = record.DataRevision != _revision;
            if (news)
            {
                _revision = record.DataRevision;
                Vector3 place = record.GetPosition();
                Vector3 speed = record.GetVec3(ZDOVars.s_velHash, Vector3.zero);
                Quaternion turn = record.GetRotation();
                news = _track.Count == 0 || !place.Equals(_place) || !speed.Equals(_speed) || !turn.Equals(_turn);
                (_place, _speed, _turn) = (place, speed, turn);
            }

            if (news)
            {
                int stamp = record.GetInt(SendStamp.Field);
                double sent = stamp == 0 ? now : _sender.Map(stamp / SendStamp.PerSecond, now);
                _play.Arrived(sent, now, stamp != 0);
                if (GroundFollow.IsOn && GroundFollow.TryGround(_place, out float ground))
                {
                    _ground.Known(_place.y, ground);
                }

                _track.Add(sent, new Spot(_place.x, _place.y, _place.z), new Spot(_speed.x, _speed.y, _speed.z), _turn,
                    _play.Gap);
            }

            if (RuleLog.Due("SmoothFigures.Read", RuleLog.DetailSeconds))
            {
                RuleLog.Every("SmoothFigures.Read", RuleLog.DetailSeconds, $"SmoothFigures.Read: {View.name}, " +
                                                                           $"news={news}");
            }
        }
    }
}
