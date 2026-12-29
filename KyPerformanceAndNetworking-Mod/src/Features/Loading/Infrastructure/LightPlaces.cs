// LightPlaces.cs - Villages, ruins and rooms are copied from lighter models, from the third time on (STR-24, STR-26).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using SoftReferenceableAssets;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     Villages, ruins and rooms are copied from lighter models, from the third time on (STR-24, STR-26). A model is
///     made in a calm frame after the second use. Whenever something does not fit, the game copies its own one.
/// </summary>
internal static class LightPlaces
{
    // a dungeon has some ten kinds of rooms, a biome some twenty kinds of places
    private const int MostModels = 120;
    private const int MostTimes = 2000;
    private const int Uses = 2;

    private static readonly Dictionary<(AssetID Id, bool Bare), LightCopy> Models = new();
    private static readonly Dictionary<(AssetID Id, bool Bare), int> Times = new();
    private static readonly Queue<(SoftReference<GameObject> Source, bool Bare)> Wanted = new();
    private static readonly HashSet<AssetID> Broken = new();
    private static GameObject _holder;

    /// <summary>Models that are there now.</summary>
    internal static int Count => Models.Count;

    /// <summary>Stands where the game copies a place.</summary>
    internal static GameObject Place(SoftReference<GameObject> source, Vector3 at, Quaternion turned)
    {
        GameObject copy = Copy(source, at, turned, null, false);
        copy = copy != null ? copy : source.Instantiate(at, turned);
        return RuleLog.Decision("LightPlaces.Place", copy);
    }

    /// <summary>
    ///     Stands where the game copies a room. A room of a place far away only has to have its connections.
    /// </summary>
    internal static GameObject Room(SoftReference<GameObject> source, Vector3 at, Quaternion turned, Transform parent,
        ZoneSystem.SpawnMode mode)
    {
        GameObject copy = Copy(source, at, turned, parent, mode == ZoneSystem.SpawnMode.Ghost);
        copy = copy != null ? copy : source.Instantiate(at, turned, parent);
        return RuleLog.Decision("LightPlaces.Room", copy);
    }

    /// <summary>
    ///     Puts our copy in the place of the game's. Expected outcome: the same code when another mod has changed that
    ///     place before us; then nothing is lighter.
    /// </summary>
    internal static List<CodeInstruction> Replace(IEnumerable<CodeInstruction> instructions, string own,
        int modeArgument)
    {
        var code = instructions.ToList();
        int place = code.FindIndex(one => one.opcode == OpCodes.Call && one.operand is MethodInfo call &&
                                          call.DeclaringType == typeof(SoftReferenceUtility) &&
                                          call.Name == nameof(SoftReferenceUtility.Instantiate));
        if (place >= 0)
        {
            code[place].operand = AccessTools.Method(typeof(LightPlaces), own);
            if (modeArgument > 0)
            {
                code.Insert(place, new CodeInstruction(OpCodes.Ldarg_S, (byte)modeArgument));
            }
        }
        else
        {
            ModLog.Info($"LightPlaces: another mod already decides how places are copied ({own})");
        }

        ModLog.Verbose($"LightPlaces.Replace: {own}, at {place} of {code.Count}");
        return code;
    }

    /// <summary>One model in a calm frame.</summary>
    internal static void Round(float now)
    {
        if (Wanted.Count > 0 && !SpareTime.Tight)
        {
            (SoftReference<GameObject> source, bool bare) = Wanted.Dequeue();
            Prepare(source, bare);
        }

        if (RuleLog.Due("LightPlaces.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LightPlaces.Round", RuleLog.DetailSeconds, $"LightPlaces.Round: at {now:0}s, " +
                                                                      $"{Models.Count} model(s), {Wanted.Count} " +
                                                                      $"wanted");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"LightPlaces.Forget: {Models.Count} model(s)");
        foreach (LightCopy model in Models.Values)
        {
            model.Forget();
        }

        Models.Clear();
        Times.Clear();
        Wanted.Clear();
        Broken.Clear();
        if (_holder != null)
        {
            Object.Destroy(_holder);
            _holder = null;
        }
    }

    private static GameObject Copy(SoftReference<GameObject> source, Vector3 at, Quaternion turned, Transform parent,
        bool bare)
    {
        (AssetID, bool) key = (source.m_assetID, bare);
        GameObject copy = null;
        if (Models.TryGetValue(key, out LightCopy model) && model.IsValid)
        {
            copy = model.Make(at, turned, parent);
        }
        else
        {
            Note(source, key);
        }

        PlaceModelUnits.Light.Counter.Count(copy != null);
        return RuleLog.Decision("LightPlaces.Copy", copy);
    }

    private static void Note(SoftReference<GameObject> source, (AssetID Id, bool Bare) key)
    {
        Times.TryGetValue(key, out int times);
        if (Times.Count < MostTimes)
        {
            Times[key] = times + 1;
        }

        if (times + 1 == Uses && Models.Count + Wanted.Count < MostModels && !Broken.Contains(key.Id))
        {
            Wanted.Enqueue((source, key.Bare));
        }

        if (RuleLog.Due("LightPlaces.Note", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LightPlaces.Note", RuleLog.DetailSeconds, $"LightPlaces.Note: used {times + 1} time(s)");
        }
    }

    private static void Prepare(SoftReference<GameObject> source, bool bare)
    {
        if (_holder == null)
        {
            _holder = new GameObject("KyPAN light models");
            _holder.SetActive(false);
        }

        try
        {
            Models[(source.m_assetID, bare)] = new LightCopy(source, _holder.transform, bare);
        }
        catch (Exception ex)
        {
            Broken.Add(source.m_assetID);
            ModLog.Warn($"LightPlaces.Prepare: this one stays as it is - {ex.GetType().FullName}: {ex.Message}");
        }

        ModLog.Verbose($"LightPlaces.Prepare: bare={bare}, {Models.Count} model(s)");
    }
}
