// LandFormulas.cs - Does another mod change how the land is calculated? (STR-20)

using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     Does another mod change how the land is calculated (STR-20)? It may not expect to be asked by several cores at
///     once, so the game does all of it itself then.
/// </summary>
internal static class LandFormulas
{
    private static readonly MethodBase[] Formulas =
    {
        AccessTools.Method(typeof(WorldGenerator), "GetBiome",
            new[] { typeof(float), typeof(float), typeof(float), typeof(bool) }),
        AccessTools.Method(typeof(WorldGenerator), "GetBiomeHeight"),
        AccessTools.Method(typeof(WorldGenerator), "GetBaseHeight"),
        AccessTools.Method(typeof(WorldGenerator), "GetPregenerationHeight")
    };

    private static WorldGenerator _land;
    private static bool _works;

    /// <summary>All cores but one: the game's other threads go on.</summary>
    internal static ParallelOptions Cores { get; } = new()
    {
        MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1)
    };

    /// <summary>
    ///     Is this land calculated by the game's own formulas? Expected outcome: true; false leaves all of it to the
    ///     game.
    /// </summary>
    internal static bool AreTheGames(WorldGenerator land)
    {
        if (!ReferenceEquals(land, _land))
        {
            _land = land;
            string rival = Rival();
            _works = rival == null;
            ModLog.Verbose($"LandFormulas.AreTheGames: a new world, the land is changed by {rival ?? "nobody"}");
        }

        return RuleLog.Decision("LandFormulas.AreTheGames", _works);
    }

    /// <summary>The mod that changes one of the formulas, or null.</summary>
    internal static string Rival()
    {
        string rival = Formulas.Select(Rival).FirstOrDefault(name => name != null);
        ModLog.Verbose($"LandFormulas.Rival: {Formulas.Length} formula(s), returns {rival ?? "<none>"}");
        return rival;
    }

    /// <summary>The mod that changes this method, or null.</summary>
    internal static string Rival(MethodBase formula)
    {
        Patches patches = Harmony.GetPatchInfo(formula);
        string rival = patches?.Owners.FirstOrDefault();
        ModLog.Verbose($"LandFormulas.Rival: {formula?.Name}, returns {rival ?? "<none>"}");
        return rival;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"LandFormulas.Forget: the last answer was {_works}");
        _land = null;
    }
}
