// OpenSky.cs - A piece without a roof looks for one again only when something was built near it (SIM-03).

using System.Collections.Generic;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

/// <summary>
///     A piece without a roof looks for one again only when something was built near it (SIM-03). In rain the game
///     sends a ray upwards from every piece in the open every four seconds. A roof that is there is already remembered
///     by the game itself.
/// </summary>
internal sealed class OpenSky
{
    private const float ShortestShare = 0.7f;

    // a tree or a rock over a piece is not a building piece; it is found after this time
    private const float LongestSeconds = 30f;
    private const int MostPieces = 400000;

    private readonly string _name;
    private readonly Dictionary<int, (int Added, Vector3 Place, float Until)> _open = new();

    /// <param name="name">What it shelters from, for the log.</param>
    internal OpenSky(string name)
    {
        _name = name;
        ModLog.Verbose($"OpenSky: {name}");
    }

    /// <summary>Against rain, and against ash in the Ashlands.</summary>
    internal static OpenSky Rain { get; } = new("rain");

    internal static OpenSky Ash { get; } = new("ash");

    /// <summary>Expected outcome: true when there was no roof and nothing was added since.</summary>
    internal bool IsStillOpen(WearNTear piece)
    {
        Vector3 place = piece.transform.position;
        bool open = _open.TryGetValue(piece.GetInstanceID(), out (int Added, Vector3 Place, float Until) last) &&
                    NewPieces.Works && last.Until > Time.time;
        open = open && last.Added == NewPieces.NumberAt(place) && last.Place == place;
        BuildingsFeature.Roofs.Counter.Count(!open);
        if (RuleLog.Due("OpenSky.IsStillOpen", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OpenSky.IsStillOpen", RuleLog.DetailSeconds, $"OpenSky.IsStillOpen: {_name}, " +
                                                                        $"{piece.name}, returns {open}");
        }

        return open;
    }

    /// <summary>The game has just looked.</summary>
    internal void Note(WearNTear piece, bool roof)
    {
        if (roof)
        {
            _open.Remove(piece.GetInstanceID());
        }
        else
        {
            if (_open.Count >= MostPieces)
            {
                _open.Clear();
            }

            // spread, so that the pieces of a house do not all look in the same second
            Vector3 place = piece.transform.position;
            _open[piece.GetInstanceID()] = (NewPieces.NumberAt(place), place,
                Time.time + LongestSeconds * Random.Range(ShortestShare, 1f));
        }

        if (RuleLog.Due("OpenSky.Note", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OpenSky.Note", RuleLog.DetailSeconds, $"OpenSky.Note: {_name}, {piece.name}, roof={roof}, " +
                                                                 $"{_open.Count} in the open");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"OpenSky.Forget: {Rain._open.Count} and {Ash._open.Count} piece(s)");
        Rain._open.Clear();
        Ash._open.Clear();
    }
}
