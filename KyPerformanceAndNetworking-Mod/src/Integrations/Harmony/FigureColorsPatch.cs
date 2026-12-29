// FigureColorsPatch.cs - Skin and hair colour are only set when they, the hair or the beard changed (SIM-22).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Figures.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Skin and hair colour are only set when they, the hair or the beard changed (SIM-22).</summary>
[HarmonyPatch(typeof(VisEquipment), "UpdateColors")]
internal static class FigureColorsPatch
{
    // seconds after which the colours are set in any case
    private const float FullSeconds = 1f;
    private const int MostFigures = 5000;
    private static readonly Dictionary<int, Colours> Shown = new();

    internal static void Forget()
    {
        ModLog.Verbose($"FigureColorsPatch.Forget: {Shown.Count} figure(s)");
        Shown.Clear();
    }

    internal static bool Prefix(VisEquipment __instance, ZNetView ___m_nview, GameObject ___m_beardItemInstance,
        GameObject ___m_hairItemInstance)
    {
        bool run;
        try
        {
            ZDO record = ___m_nview.GetZDO();
            run = record == null || IsNew(__instance.GetInstanceID(), new Colours(
                record.GetVec3(ZDOVars.s_skinColor, Vector3.one), record.GetVec3(ZDOVars.s_hairColor, Vector3.one),
                ___m_beardItemInstance, ___m_hairItemInstance));
        }
        catch (Exception ex)
        {
            ModLog.Warn($"FigureColorsPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(FiguresFeature.Equipment, ex);
            run = !LifecycleRules.IsAttached(FiguresFeature.Equipment.State);
        }

        if (RuleLog.Due("FigureColorsPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FigureColorsPatch", RuleLog.DetailSeconds, $"FigureColorsPatch: the game's method " +
                                                                      $"runs={run}");
        }

        return run;
    }

    private static bool IsNew(int id, Colours now)
    {
        bool due = !Shown.TryGetValue(id, out Colours last) || Time.time >= last.FullAt || !last.Matches(now);
        if (due)
        {
            if (Shown.Count >= MostFigures)
            {
                Shown.Clear();
            }

            Shown[id] = now;
        }

        if (RuleLog.Due("FigureColorsPatch.IsNew", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FigureColorsPatch.IsNew", RuleLog.DetailSeconds,
                $"FigureColorsPatch.IsNew: id={id} -> {due}, known={Shown.Count}");
        }

        return due;
    }

    private readonly record struct Colours
    {
        private readonly GameObject _beardObject;
        private readonly Vector3 _hair;
        private readonly GameObject _hairObject;
        private readonly Vector3 _skin;

        internal Colours(Vector3 skin, Vector3 hair, GameObject beardObject, GameObject hairObject)
        {
            _skin = skin;
            _hair = hair;
            _beardObject = beardObject;
            _hairObject = hairObject;
            FullAt = Time.time + FullSeconds;
            if (RuleLog.Due("FigureColorsPatch.Colours", RuleLog.DetailSeconds))
            {
                RuleLog.Every("FigureColorsPatch.Colours", RuleLog.DetailSeconds,
                    $"FigureColorsPatch.Colours: skin={skin}, hair={hair}");
            }
        }

        internal float FullAt { get; }

        internal bool Matches(Colours other)
        {
            bool result = _skin.Equals(other._skin) && _hair.Equals(other._hair) &&
                          ReferenceEquals(_beardObject, other._beardObject) &&
                          ReferenceEquals(_hairObject, other._hairObject);
            return RuleLog.Decision("FigureColorsPatch.Matches", result);
        }
    }
}
