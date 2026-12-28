// Panorama.cs - Which of the waiting pieces will be seen from a place, before any of them exists? (STR-31)

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     Which of the waiting pieces will be seen from a place, before any of them exists (STR-31)? When a loading screen
///     went away, the twenty thousand nearest objects stood there, most of them inside of walls, and behind the first
///     tower was a bare hill instead of the houses (user, 2026-12-27). Here every waiting piece is a ball in a coarse
///     picture of all directions, and the nearest one in each spot of that picture is seen.
/// </summary>
internal sealed class Panorama
{
    // a spot is about a third of a degree: 60 cm at a distance of 100 m
    private const int Columns = 1024;
    private const int Rows = 256;
    private const double Spot = 2d * Math.PI / Columns;

    // a beam or a fence hides less than its ball, so a ball covers only this part of itself
    private const double Covers = 0.6d;

    // nobody sees the outside of what he stands in
    private const double Nearest = 1d;

    private readonly double[] _depth = new double[Columns * Rows];
    private readonly List<double> _shares = new();
    private readonly int[] _who = new int[Columns * Rows];

    /// <summary>So many pieces are in the picture, seen or not.</summary>
    internal int Count => _shares.Count;

    internal void Clear()
    {
        RuleLog.Verbose($"Panorama.Clear: {Count} piece(s)");
        _shares.Clear();
        for (int i = 0; i < _depth.Length; i++)
        {
            _depth[i] = double.MaxValue;
        }
    }

    /// <summary>One more piece. They are numbered in the order in which they come, from 0.</summary>
    /// <param name="east">How far it is from the eye, in metres.</param>
    /// <param name="up">How much higher than the eye.</param>
    /// <param name="north">How far to the north.</param>
    /// <param name="half">Half of its size.</param>
    internal void Add(float east, float up, float north, float half)
    {
        double flat = Math.Sqrt(east * east + north * north);
        double metres = Math.Sqrt(flat * flat + up * up);
        double share = half / Math.Max(Nearest, metres);
        int one = _shares.Count;
        _shares.Add(share);
        if (metres > Nearest + half)
        {
            int middle = (int)Math.Floor(Math.Atan2(east, north) / Spot);
            int height = (int)Math.Floor(Math.Atan2(up, flat) / Spot) + Rows / 2;
            int wide = (int)(share * Covers / Spot);
            for (int row = Math.Max(0, height - wide); row <= Math.Min(Rows - 1, height + wide); row++)
            {
                for (int column = middle - wide; column <= middle + wide; column++)
                {
                    Cover(row * Columns + (column + Units.Twice * Columns) % Columns, metres, one);
                }
            }
        }

        if (RuleLog.Due("Panorama.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Panorama.Add", RuleLog.DetailSeconds, $"Panorama.Add: {one}, {metres:0} m away");
        }
    }

    /// <summary>The numbers of those that are seen, the largest in the picture first.</summary>
    /// <param name="most">Not more than so many.</param>
    internal List<int> Seen(int most)
    {
        var seen = new HashSet<int>();
        for (int i = 0; i < _depth.Length; i++)
        {
            if (_depth[i] < double.MaxValue)
            {
                seen.Add(_who[i]);
            }
        }

        var result = seen.OrderByDescending(one => _shares[one]).ThenBy(one => one).Take(most).ToList();
        RuleLog.Verbose($"Panorama.Seen: {seen.Count} of {Count}, returns {result.Count}");
        return result;
    }

    private void Cover(int spot, double metres, int one)
    {
        bool nearer = metres < _depth[spot];
        if (nearer)
        {
            _depth[spot] = metres;
            _who[spot] = one;
        }

        if (RuleLog.Due("Panorama.Cover", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Panorama.Cover", RuleLog.DetailSeconds, $"Panorama.Cover: spot {spot}, nearer={nearer}");
        }
    }
}
