// StreamSearch.cs - Where the streams of a world begin and end is calculated on several cores (STR-20).

using System.Threading.Tasks;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using UnityEngine;
using Random = UnityEngine.Random;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     Where the streams of a world begin and end is calculated on several cores (STR-20). The game throws its dice up
///     to a hundred times for each of six thousand streams. Here the dice are thrown ahead for a few tries, their
///     heights are calculated at once, the first that fits counts, and the dice go back to where they stood after it.
///     The first ones of every world are looked for by the game too: with any difference it does all of it itself.
/// </summary>
internal static class StreamSearch
{
    private const int Batch = 32;
    private const int Proofs = 5;
    private const float Edge = 10000f;

    // the places of the values in the arguments of the game's two methods
    private const int Lowest = 1;
    private const int Highest = 2;
    private const int BeginPlace = 3;
    private const int BeginHeight = 4;
    private const int EndPlace = 6;
    private static readonly float[] Heights = new float[Batch];
    private static readonly Vector2[] Places = new Vector2[Batch];
    private static Random.State _dice;
    private static WorldGenerator _land;
    private static (bool Found, Vector2 Place, float Height, Random.State Dice) _ours;
    private static bool _proving;
    private static (int Starts, int Ends) _done;

    /// <summary>
    ///     A place where a stream can begin. Expected outcome: true when it is in the arguments; false when the game
    ///     has to look too.
    /// </summary>
    internal static bool TryStart(WorldGenerator land, object[] arguments, ref bool found)
    {
        bool done = false;
        if (LandFormulas.AreTheGames(land))
        {
            Meet(land);
            (float low, float high) = ((float)arguments[Lowest], (float)arguments[Highest]);
            bool rivers = (bool)arguments[5];
            Random.State before = Random.state;
            int hit = FirstHit.Find((int)arguments[0], Batch, count =>
            {
                _dice = Random.state;
                for (int i = 0; i < count; i++)
                {
                    float east = Random.Range(-Edge, Edge);
                    Places[i] = new Vector2(east, Random.Range(-Edge, Edge));
                }

                Measure(land, rivers, count);
            }, i => Heights[i] > low && Heights[i] < high, used => ThrowAgain(2 * used, -Edge, Edge));
            _done.Starts++;
            done = Settle(hit, _done.Starts, before);
            if (done)
            {
                (found, arguments[BeginPlace], arguments[BeginHeight]) = (_ours.Found, _ours.Place, _ours.Height);
            }
        }

        return RuleLog.Decision("StreamSearch.TryStart", done);
    }

    /// <summary>A place where the stream can end, as <see cref="TryStart" />.</summary>
    internal static bool TryEnd(WorldGenerator land, object[] arguments, ref bool found)
    {
        bool done = false;
        if (LandFormulas.AreTheGames(land))
        {
            Meet(land);
            int tries = (int)arguments[0];
            (float low, float high) = ((float)arguments[Lowest], (float)arguments[Highest]);
            var start = (Vector2)arguments[3];
            float far = (float)arguments[5];
            float step = (float)(((double)far - (float)arguments[4]) / tries);
            bool rivers = (bool)arguments[7];
            Random.State before = Random.state;
            int hit = FirstHit.Find(tries, Batch, count =>
            {
                _dice = Random.state;
                for (int i = 0; i < count; i++)
                {
                    far = (float)((double)far - step);
                    float way = Random.Range(0f, Mathf.PI * 2f);
                    Places[i] = start + new Vector2(Mathf.Sin(way), Mathf.Cos(way)) * far;
                }

                Measure(land, rivers, count);
            }, i => Heights[i] > low && Heights[i] < high, used => ThrowAgain(used, 0f, Mathf.PI * 2f));
            _done.Ends++;
            done = Settle(hit, _done.Ends, before);
            if (done)
            {
                (found, arguments[EndPlace]) = (_ours.Found, _ours.Place);
            }
        }

        return RuleLog.Decision("StreamSearch.TryEnd", done);
    }

    /// <summary>The game has looked too: is it the same place, and do the dice stand the same?</summary>
    internal static void Compare(bool found, Vector2 place, float? height)
    {
        bool proves = _proving;
        _proving = false;
        if (proves)
        {
            bool same = found == _ours.Found && place.Equals(_ours.Place) &&
                        Exactly.Same(height ?? _ours.Height, _ours.Height) && Random.state.Equals(_ours.Dice);
            LoadingFeature.WorldMap.Compare(same,
                $"a stream at {place.x:0.0}/{place.y:0.0}, ours {_ours.Place.x:0.0}/{_ours.Place.y:0.0}");
        }

        if (RuleLog.Due("StreamSearch.Compare", RuleLog.StatusSeconds))
        {
            RuleLog.Every("StreamSearch.Compare", RuleLog.StatusSeconds,
                $"StreamSearch.Compare: {proves}, {_done.Starts} begin(s), {_done.Ends} end(s)");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"StreamSearch.Forget: {_done.Starts} begin(s), {_done.Ends} end(s)");
        _land = null;
        _proving = false;
    }

    private static void Meet(WorldGenerator land)
    {
        if (!ReferenceEquals(land, _land))
        {
            ModLog.Verbose($"StreamSearch.Meet: a new world, {_done.Starts} begin(s) in the last one");
            _land = land;
            _done = default;
        }
    }

    // the game looks too for the first ones of a world, from the same dice
    private static bool Settle(int hit, int number, Random.State before)
    {
        bool found = hit >= 0;
        _ours = (found, found ? Places[hit] : Vector2.zero, found ? Heights[hit] : 0f, Random.state);
        _proving = number <= Proofs || CheckMode.On;
        if (_proving)
        {
            Random.state = before;
        }

        return RuleLog.Decision("StreamSearch.Settle", !_proving);
    }

    private static void Measure(WorldGenerator land, bool rivers, int count)
    {
        Parallel.For(0, count, LandFormulas.Cores,
            i => Heights[i] = land.GetPregenerationHeight(Places[i].x, Places[i].y, rivers));
        if (RuleLog.Due("StreamSearch.Measure", RuleLog.StatusSeconds))
        {
            RuleLog.Every("StreamSearch.Measure", RuleLog.StatusSeconds, $"StreamSearch.Measure: {count} height(s)");
        }
    }

    private static void ThrowAgain(int times, float low, float high)
    {
        Random.state = _dice;
        for (int i = 0; i < times; i++)
        {
            Random.Range(low, high);
        }

        if (RuleLog.Due("StreamSearch.ThrowAgain", RuleLog.StatusSeconds))
        {
            RuleLog.Every("StreamSearch.ThrowAgain", RuleLog.StatusSeconds, $"StreamSearch.ThrowAgain: {times}");
        }
    }
}
