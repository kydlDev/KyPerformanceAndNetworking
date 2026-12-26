// LightListeners.cs - All flickering lights hear of new graphics settings through one listener (SIM-29).

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Features.Ambience.Infrastructure;

/// <summary>
///     All flickering lights hear of new graphics settings through one listener (SIM-29). In the game every light
///     listens itself, and each one that comes or goes copies the list of all others: with 5,000 lights that is 40 KB
///     of garbage per light.
/// </summary>
internal static class LightListeners
{
    private static readonly Dictionary<object, Action> Waiting = new();

    internal static void Begin()
    {
        GraphicsSettingsManager.GraphicsSettingsChanged += Tell;
        ModLog.Verbose($"LightListeners.Begin: {Waiting.Count} light(s)");
    }

    /// <summary>From now on every light listens itself again.</summary>
    internal static void End()
    {
        GraphicsSettingsManager.GraphicsSettingsChanged -= Tell;
        foreach (Action one in Waiting.Values)
        {
            GraphicsSettingsManager.GraphicsSettingsChanged += one;
        }

        ModLog.Verbose($"LightListeners.End: {Waiting.Count} light(s) listen themselves");
        Waiting.Clear();
    }

    /// <summary>Instead of the game's own list.</summary>
    internal static void Add(Action light)
    {
        Waiting[light.Target] = light;
        AmbienceFeature.Listeners.Counter.Count(true);
        if (RuleLog.Due("LightListeners.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LightListeners.Add", RuleLog.DetailSeconds, $"LightListeners.Add: {Waiting.Count} light(s)");
        }
    }

    /// <summary>A light that began to listen before this feature did is in the game's list.</summary>
    internal static void Remove(Action light)
    {
        bool ours = Waiting.Remove(light.Target);
        if (!ours)
        {
            GraphicsSettingsManager.GraphicsSettingsChanged -= light;
        }

        if (RuleLog.Due("LightListeners.Remove", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LightListeners.Remove", RuleLog.DetailSeconds, $"LightListeners.Remove: ours={ours}, " +
                                                                          $"{Waiting.Count} left");
        }
    }

    // a light may leave the list while it is told
    private static void Tell()
    {
        ModLog.Verbose($"LightListeners.Tell: {Waiting.Count} light(s)");
        Waiting.Values.ToList().ForEach(one => one());
    }
}
