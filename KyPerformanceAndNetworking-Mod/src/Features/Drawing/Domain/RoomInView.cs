// RoomInView.cs - Which places of the room does the camera see, one distance after the other? (REN-28)

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     Which places of the room does the camera see, one distance after the other (REN-28)? The whole width and height
///     of the screen is looked at, so no cloud of a storm shows at its edges, also on a very wide one.
/// </summary>
internal sealed class RoomInView
{
    /// <summary>Farther away nothing is looked for: no room is that long.</summary>
    internal const float Farthest = 48f;

    private const float Step = 0.5f;
    private const int Across = 9;
    private const int High = 3;

    private readonly List<(float X, float Y, float Z)>[] _places = Enumerable.Range(0, (int)(Farthest / Step))
        .Select(_ => new List<(float X, float Y, float Z)>()).ToArray();

    /// <summary>The camera has moved. Expected outcome: only places below a roof are kept.</summary>
    internal void Look(StormView view, Func<float, float, float, bool> indoors)
    {
        int count = 0;
        for (int i = 0; i < _places.Length; i++)
        {
            float away = (i + 0.5f) * Step;
            _places[i].Clear();
            for (int point = 0; view.InHouse && point < Across * High; point++)
            {
                (float X, float Y, float Z) place =
                    view.At(away, Share(point % Across, Across), Share(point / Across, High));
                if (indoors(place.X, place.Y, place.Z))
                {
                    _places[i].Add(place);
                }
            }

            count += _places[i].Count;
        }

        if (RuleLog.Due("RoomInView.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RoomInView.Look", RuleLog.DetailSeconds, $"RoomInView.Look: {count} place(s) of the room, " +
                                                                    $"in a house={view.InHouse}");
        }
    }

    /// <summary>Does a flat picture that faces the camera cover a place of the room?</summary>
    /// <param name="away">How far ahead of the camera it stands.</param>
    /// <param name="middle">Its middle.</param>
    /// <param name="size">How wide it is.</param>
    internal bool IsCoveredBy(float away, (float X, float Y, float Z) middle, float size)
    {
        bool covered = false;
        if (away > 0f && away < Farthest)
        {
            // the picture is a square that can be turned: its corners reach farther than its sides
            float reach = size * size / 2f;
            foreach ((float X, float Y, float Z) place in _places[(int)(away / Step)])
            {
                float x = place.X - middle.X;
                float y = place.Y - middle.Y;
                float z = place.Z - middle.Z;
                covered = covered || x * x + y * y + z * z < reach;
            }
        }

        return RuleLog.Decision("RoomInView.IsCoveredBy", covered);
    }

    // -1 is one edge of the screen, 1 the other
    private static float Share(int number, int all)
    {
        return RuleLog.Decision("RoomInView.Share", number * (float)Units.Twice / (all - 1) - 1f);
    }
}
