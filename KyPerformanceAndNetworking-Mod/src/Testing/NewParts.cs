// NewParts.cs - Switches single parts of the mod off and on, for tests and comparisons (FND-19).

using System;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Ambience.Infrastructure;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Testing;

/// <summary>
///     Switches single parts of the mod off and on, for tests and comparisons (FND-19). Only parts without a setting of
///     their own: a player has no use for them. A benchmark names them behind the command line of the game, so the
///     whole start is measured with them or without them, and the log says which ones.
/// </summary>
internal static class NewParts
{
    private const string Everything = "all";

    private static readonly (string Name, Func<bool> IsOn, Action<bool> Switch)[] All =
    {
        ("shadows", () => ShadowSteps.Simple, Shadows),
        ("smoke", () => SmokeLimitPatch.FadesAtOnce, on => SmokeLimitPatch.FadesAtOnce = on),
        ("sounds", () => EqualSounds.On, on => EqualSounds.On = on),
        ("silence", () => FarSounds.SilentRest, on => FarSounds.SilentRest = on),
        ("meshes", () => HeldBlocks.On && RecordBlocks.On, Meshes)
    };

    /// <summary>What the command line asks for.</summary>
    internal static void Begin(string[] line)
    {
        foreach ((string part, bool on) in PartChoice.Of(line))
        {
            Switch(part, on);
        }

        ModLog.Verbose($"NewParts.Begin: {Text()}");
    }

    /// <summary>Returns whether there is such a part.</summary>
    internal static bool Switch(string name, bool on)
    {
        var chosen = All.Where(part => name == Everything || part.Name == name).ToList();
        chosen.ForEach(part => part.Switch(on));
        if (chosen.Count == 0)
        {
            ModLog.Warn($"There is no part \"{name}\". Known: {string.Join(", ", All.Select(part => part.Name))}");
        }
        else
        {
            ModLog.Info($"For a test, {name} is {(on ? "on" : "off")}: {Text()}");
        }

        return chosen.Count > 0;
    }

    /// <summary>Which parts are on, for example "shadows=on, smoke=off".</summary>
    internal static string Text()
    {
        return string.Join(", ", All.Select(part => $"{part.Name}={(part.IsOn() ? "on" : "off")}"));
    }

    private static void Shadows(bool simple)
    {
        ShadowSteps.Simple = simple;
        FarBuildings.Forget();
    }

    private static void Meshes(bool on)
    {
        HeldBlocks.On = on;
        RecordBlocks.Switch(on);
    }
}
