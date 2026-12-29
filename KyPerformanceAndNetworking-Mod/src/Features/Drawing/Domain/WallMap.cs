// WallMap.cs - Where are closed walls, and does one of them end a look? (REN-05)

using System;
using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     Where are closed walls, and does one of them end a look (REN-05)? The engine needs twenty millionths of a second
///     for one ray through a large base, and only while the game waits. This knows walls only and may be asked on
///     another thread, as long as nobody changes it meanwhile. Its squares repeat every 256 m, which costs a few more
///     comparisons and never a wrong answer, because the walls themselves are compared.
/// </summary>
internal sealed class WallMap
{
    private const float Side = 2f;
    private const int Across = 128;
    private const int High = 32;
    private const int None = -1;
    private const int MostSteps = 400;
    private const float Close = 0.6f;

    private readonly int[] _first = new int[Across * High * Across];
    private readonly Stack<int> _freeBoxes = new();
    private readonly Stack<int> _freeNotes = new();
    private readonly Dictionary<int, List<int>> _pieces = new();
    private WallBox[] _boxes = new WallBox[1024];
    private (int Box, int Next)[] _notes = new (int, int)[4096];
    private int _usedBoxes;
    private int _usedNotes;

    internal WallMap()
    {
        for (int i = 0; i < _first.Length; i++)
        {
            _first[i] = None;
        }

        RuleLog.Verbose($"WallMap: {_first.Length} square(s)");
    }

    /// <summary>How many pieces it knows.</summary>
    internal int Pieces => _pieces.Count;

    /// <summary>Places it has made for boxes and for notes; those of walls that are gone are used again.</summary>
    internal (int Boxes, int Notes) Room => (_boxes.Length, _notes.Length);

    internal void Add(int piece, WallBox wall)
    {
        int box = _freeBoxes.Count > 0 ? _freeBoxes.Pop() : _usedBoxes++;
        if (box >= _boxes.Length)
        {
            Array.Resize(ref _boxes, _boxes.Length * Units.Twice);
        }

        _boxes[box] = wall;
        if (!_pieces.TryGetValue(piece, out List<int> boxes))
        {
            _pieces[piece] = boxes = new List<int>(1);
        }

        boxes.Add(box);
        foreach (int square in Squares(wall))
        {
            int note = _freeNotes.Count > 0 ? _freeNotes.Pop() : _usedNotes++;
            if (note >= _notes.Length)
            {
                Array.Resize(ref _notes, _notes.Length * Units.Twice);
            }

            _notes[note] = (box, _first[square]);
            _first[square] = note;
        }

        if (RuleLog.Due("WallMap.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WallMap.Add", RuleLog.DetailSeconds, $"WallMap.Add: {_pieces.Count} piece(s), " +
                                                                $"{_usedBoxes} box(es), {_usedNotes} note(s)");
        }
    }

    /// <summary>The piece is gone. Expected outcome: false when it was no wall.</summary>
    internal bool Remove(int piece)
    {
        bool known = _pieces.TryGetValue(piece, out List<int> boxes);
        if (known)
        {
            foreach (int box in boxes)
            {
                foreach (int square in Squares(_boxes[box]))
                {
                    Erase(square, box);
                }

                // a thing may still remember it: nothing ends at a wall without size
                _boxes[box] = default;
                _freeBoxes.Push(box);
            }

            _pieces.Remove(piece);
        }

        return RuleLog.Decision("WallMap.Remove", known);
    }

    /// <summary>Does a wall end the look from here to there? A wall that the thing itself hangs on does not.</summary>
    /// <param name="from">Where the look begins.</param>
    /// <param name="to">Where it should end.</param>
    /// <param name="thing">What is looked at.</param>
    /// <param name="wall">
    ///     The wall that ended the look before: most often it still stands in the way, and no other has to be asked.
    /// </param>
    internal bool IsBlocked(in Spot from, in Spot to, in ThingBox thing, ref int wall)
    {
        var way = new Spot(to.X - from.X, to.Y - from.Y, to.Z - from.Z);
        float length = (float)Math.Sqrt(way.Dot(way));
        float last = length > Close ? 1f - Close / length : 0f;
        bool blocked = Ends(wall, from, way, last, thing);
        (int x, int turnX, float nextX, float stepX) = Begin(from.X, way.X);
        (int y, int turnY, float nextY, float stepY) = Begin(from.Y, way.Y);
        (int z, int turnZ, float nextZ, float stepZ) = Begin(from.Z, way.Z);
        float at = 0f;
        for (int i = 0; i < MostSteps && at < last && !blocked; i++)
        {
            blocked = IsBlockedIn(SquareOf(x, y, z), from, way, last, thing, ref wall);
            at = Math.Min(nextX, Math.Min(nextY, nextZ));
            if (at >= nextX)
            {
                x += turnX;
                nextX += stepX;
            }
            else if (at >= nextY)
            {
                y += turnY;
                nextY += stepY;
            }
            else
            {
                z += turnZ;
                nextZ += stepZ;
            }
        }

        if (RuleLog.Take("WallMap.IsBlocked", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"WallMap.IsBlocked: {length:0.0}m, returns {blocked}");
        }

        return blocked;
    }

    private bool IsBlockedIn(int square, in Spot from, in Spot way, float last, in ThingBox thing, ref int wall)
    {
        bool blocked = false;
        for (int note = _first[square]; note != None && !blocked; note = _notes[note].Next)
        {
            blocked = Ends(_notes[note].Box, from, way, last, thing);
            wall = blocked ? _notes[note].Box : wall;
        }

        if (RuleLog.Take("WallMap.IsBlockedIn", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"WallMap.IsBlockedIn: square {square}, returns {blocked}");
        }

        return blocked;
    }

    private bool Ends(int wall, in Spot from, in Spot way, float last, in ThingBox thing)
    {
        float entry = _boxes[wall].Entry(from, way);
        bool ends = entry > 0f && entry < last && thing.Distance(new Spot(from.X + way.X * entry,
            from.Y + way.Y * entry, from.Z + way.Z * entry)) > 0f;
        if (RuleLog.Take("WallMap.Ends", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"WallMap.Ends: wall {wall} at {entry:0.00}, returns {ends}");
        }

        return ends;
    }

    // the first square, on which side the next one lies, the share of the way until it, and for each further one
    private static (int Square, int Turn, float Next, float Step) Begin(float from, float way)
    {
        int square = (int)Math.Floor(from / Side);
        int turn = way > 0f ? 1 : -1;
        float edge = (way > 0f ? square + 1 : square) * Side;
        bool moves = Math.Abs(way) > 0f;
        (int, int, float, float) result = moves
            ? (square, turn, (edge - from) / way, Side / Math.Abs(way))
            : (square, turn, float.MaxValue, 0f);
        if (RuleLog.Take("WallMap.Begin", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"WallMap.Begin: returns {result}");
        }

        return result;
    }

    private void Erase(int square, int box)
    {
        int before = None;
        int note = _first[square];
        while (note != None && _notes[note].Box != box)
        {
            before = note;
            note = _notes[note].Next;
        }

        if (note != None && before == None)
        {
            _first[square] = _notes[note].Next;
        }
        else if (note != None)
        {
            _notes[before].Next = _notes[note].Next;
        }
        else
        {
            // squares repeat, so a very large wall can meet the same one twice
        }

        if (note != None)
        {
            _freeNotes.Push(note);
        }

        if (RuleLog.Due("WallMap.Erase", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WallMap.Erase", RuleLog.DetailSeconds, $"WallMap.Erase: square {square}, box {box}");
        }
    }

    private static List<int> Squares(WallBox wall)
    {
        Spot reach = wall.Reach();
        var squares = new List<int>();
        for (int x = Down(wall.Center.X - reach.X); x <= Down(wall.Center.X + reach.X); x++)
        {
            for (int y = Down(wall.Center.Y - reach.Y); y <= Down(wall.Center.Y + reach.Y); y++)
            {
                for (int z = Down(wall.Center.Z - reach.Z); z <= Down(wall.Center.Z + reach.Z); z++)
                {
                    squares.Add(SquareOf(x, y, z));
                }
            }
        }

        if (RuleLog.Due("WallMap.Squares", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WallMap.Squares", RuleLog.DetailSeconds, $"WallMap.Squares: returns {squares.Count}");
        }

        return squares;
    }

    private static int Down(float metres)
    {
        return RuleLog.Decision("WallMap.Down", (int)Math.Floor(metres / Side));
    }

    private static int SquareOf(int x, int y, int z)
    {
        int square = ((x & (Across - 1)) * High + (y & (High - 1))) * Across + (z & (Across - 1));
        if (RuleLog.Take("WallMap.SquareOf", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"WallMap.SquareOf: {x}/{y}/{z}, returns {square}");
        }

        return square;
    }
}
