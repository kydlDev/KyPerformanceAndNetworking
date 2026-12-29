// WatchedThing.cs - What the search behind walls knows of one thing (REN-05).

using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>What the search behind walls knows of one thing (REN-05).</summary>
internal record struct WatchedThing
{
    internal ThingBox Box;
    internal bool Hidden;
    private int _look;
    private int _misses;
    private int _wall;

    /// <summary>One look at it, on any thread. Expected outcome: true when it is hidden or seen since now.</summary>
    /// <param name="walls">Nobody may change them meanwhile.</param>
    /// <param name="eye">Where the camera is.</param>
    /// <param name="soon">Where it will be in a moment: every second ray starts there.</param>
    internal bool HasChanged(WallMap walls, in Spot eye, in Spot soon)
    {
        bool seen = Box.Distance(eye) < HiddenRules.Beside;
        for (int ray = 0; ray < HiddenRules.Rays && !seen; ray++)
        {
            Spot place = Box.At(HiddenRules.Place(_look, ray));
            seen = !walls.IsBlocked(ray % Units.Twice == 0 ? eye : soon, place, Box, ref _wall);
        }

        _look = (_look + 1) % HiddenRules.Places;
        _misses = HiddenRules.Next(_misses, seen);
        bool hidden = HiddenRules.IsHidden(_misses);
        bool changed = hidden != Hidden;
        Hidden = hidden;
        if (RuleLog.Take("WatchedThing.HasChanged", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"WatchedThing.HasChanged: seen={seen}, hidden={hidden}, returns {changed}");
        }

        return changed;
    }
}
