// HighGround.cs - Ground that was raised or lowered more than 8 m stays as it was built (OPT-09).

using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Gameplay.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

/// <summary>
///     Ground that was raised or lowered more than 8 m stays as it was built (OPT-09). The game keeps the full height
///     in the saved world and only cuts it off when it loads the ground, so nothing is lost while this is off.
/// </summary>
internal static class HighGround
{
    private static readonly MethodInfo GameLimit = AccessTools.Method(typeof(Mathf), nameof(Mathf.Clamp),
        new[] { typeof(float), typeof(float), typeof(float) });

    private static readonly MethodInfo OwnLimit = AccessTools.Method(typeof(HighGround), nameof(Limit));

    private static readonly AccessTools.FieldRef<List<Heightmap>> Loaded =
        AccessTools.StaticFieldRefAccess<List<Heightmap>>(AccessTools.Field(typeof(Heightmap), "s_heightmaps"));

    private static float _metres = GroundReach.Usual;

    /// <summary>
    ///     Stands where the game limits a height. Called for every point of the ground, so it asks nobody.
    /// </summary>
    internal static float Limit(float value, float least, float most)
    {
        float result = _metres > GroundReach.Usual
            ? GroundReach.Limit(value, least, most, _metres)
            : Mathf.Clamp(value, least, most);
        if (RuleLog.Due("HighGround.Limit", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HighGround.Limit", RuleLog.DetailSeconds, $"HighGround.Limit: {value:0.0} in {least:0.0} " +
                                                                     $"to {most:0.0}, returns {result:0.0}");
        }

        return result;
    }

    /// <summary>
    ///     Every tick: the server's word or the number of metres may have changed. Expected outcome: the loaded ground
    ///     is made again when it did.
    /// </summary>
    internal static void Round(float seconds)
    {
        Use(GroundReach.Metres(ServerChoice.Allows, GameplaySettings.GroundMetres.Value));
        if (RuleLog.Due("HighGround.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HighGround.Round", RuleLog.DetailSeconds, $"HighGround.Round: {_metres:0} m, " +
                                                                     $"{seconds:0.000} s");
        }
    }

    /// <summary>In a new world the right number counts at once.</summary>
    internal static void Begin()
    {
        ModLog.Verbose($"HighGround.Begin: {_metres:0} m");
        Round(0f);
    }

    /// <summary>The game's own limit counts again.</summary>
    internal static void Forget()
    {
        Use(GroundReach.Usual);
        ModLog.Verbose($"HighGround.Forget: {_metres:0} m");
    }

    /// <summary>
    ///     Puts our limit in the place of the game's. Expected outcome: the same code when another mod has changed the
    ///     limit before us; then that mod decides.
    /// </summary>
    internal static List<CodeInstruction> Widen(IEnumerable<CodeInstruction> instructions, string method)
    {
        var code = instructions.ToList();
        var places = code.Where(one => one.Calls(GameLimit)).ToList();
        places.ForEach(one => one.operand = OwnLimit);
        ModLog.Verbose($"HighGround.Widen: {method}, {places.Count} place(s) changed");
        if (places.Count == 0)
        {
            ModLog.Info($"HighGround: another mod already decides how high the ground may be ({method})");
        }

        return code;
    }

    private static void Use(float metres)
    {
        if (!Mathf.Approximately(metres, _metres))
        {
            ModLog.State("height of changed ground", $"{_metres:0} m", $"{metres:0} m", "Keep High And Deep Ground");
            _metres = metres;
            Loaded().Where(one => one != null).ToList().ForEach(one => one.Poke(1));
        }

        if (RuleLog.Due("HighGround.Use", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HighGround.Use", RuleLog.DetailSeconds, $"HighGround.Use: {_metres:0} m");
        }
    }
}
