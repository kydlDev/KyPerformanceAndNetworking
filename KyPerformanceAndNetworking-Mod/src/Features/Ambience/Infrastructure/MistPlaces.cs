// MistPlaces.cs - Reads the places of all mist sources and wisp lights once per round (REN-11).

using System.Collections.Generic;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Ambience.Infrastructure;

/// <summary>
///     Reads the places of all mist sources and wisp lights once per round (REN-11). Ten times a second the game picks
///     thousands of points for new mist and asks for each of them whether it lies inside another source or a light.
///     Every time it asks the engine again where each one is, although none of them moves meanwhile. The rules here are
///     the game's own, and only while it makes mist: everybody else gets the game's answer.
/// </summary>
internal static class MistPlaces
{
    private static readonly List<Source> Sources = new();
    private static readonly List<Clear> Lights = new();
    private static int _frame = -1;

    /// <summary>The game is making mist now.</summary>
    internal static bool IsOpen { get; private set; }

    internal static void Open()
    {
        IsOpen = true;
        if (Time.frameCount != _frame)
        {
            _frame = Time.frameCount;
            Sources.Clear();
            foreach (Mister one in Mister.GetMisters())
            {
                Vector3 place = one.transform.position;
                Sources.Add(new Source
                {
                    Who = one,
                    Place = place,
                    Radius = one.m_radius,
                    Top = place.y + one.m_height
                });
            }

            Lights.Clear();
            foreach (Demister one in Demister.GetDemisters())
            {
                Lights.Add(new Clear
                {
                    Who = one,
                    Place = one.transform.position,
                    Range = one.m_forceField.endRange
                });
            }
        }

        if (RuleLog.Due("MistPlaces.Open", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MistPlaces.Open", RuleLog.DetailSeconds, $"MistPlaces.Open: {Sources.Count} source(s), " +
                                                                    $"{Lights.Count} light(s)");
        }
    }

    internal static void Close()
    {
        IsOpen = false;
        if (RuleLog.Due("MistPlaces.Close", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MistPlaces.Close", RuleLog.DetailSeconds, $"MistPlaces.Close: frame {_frame}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"MistPlaces.Forget: {Sources.Count} source(s)");
        IsOpen = false;
        Sources.Clear();
        Lights.Clear();
        _frame = -1;
    }

    /// <summary>Is this ball inside the mist of any source? The same as Mister.InsideMister.</summary>
    internal static bool InMist(Vector3 place, float radius)
    {
        bool inside = false;
        for (int i = 0; i < Sources.Count && !inside; i++)
        {
            Source one = Sources[i];
            inside = Vector3.Distance(one.Place, place) < one.Radius + radius && place.y - radius < one.Top;
        }

        return RuleLog.Decision("MistPlaces.InMist", inside);
    }

    /// <summary>The same as Mister.IsInsideOtherMister.</summary>
    internal static bool InOtherMist(Vector3 place, Mister except)
    {
        bool inside = false;
        for (int i = 0; i < Sources.Count && !inside; i++)
        {
            Source one = Sources[i];
            inside = Vector3.Distance(place, one.Place) < one.Radius && place.y < one.Top &&
                     !ReferenceEquals(one.Who, except);
        }

        return RuleLog.Decision("MistPlaces.InOtherMist", inside);
    }

    /// <summary>The same as ParticleMist.IsInsideOtherDemister.</summary>
    internal static bool InOtherLight(Vector3 place, float radius, Demister except)
    {
        bool inside = false;
        for (int i = 0; i < Lights.Count && !inside; i++)
        {
            Clear one = Lights[i];
            inside = Vector3.Distance(one.Place, place) + radius < one.Range && !ReferenceEquals(one.Who, except);
        }

        return RuleLog.Decision("MistPlaces.InOtherLight", inside);
    }

    private record struct Source
    {
        internal Vector3 Place;
        internal float Radius, Top;
        internal Mister Who;
    }

    private record struct Clear
    {
        internal Vector3 Place;
        internal float Range;
        internal Demister Who;
    }
}
