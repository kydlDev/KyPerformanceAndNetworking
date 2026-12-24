// BuildingDust.cs - Less dust when something is built or breaks, and less smoke over fires in the open (OPT-06).

using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Gameplay.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

/// <summary>
///     Less dust when something is built or breaks, and less smoke over fires in the open (OPT-06). Smoke that can
///     gather under a roof or between walls stays as it is: it puts fires out and hurts. So does all smoke of and near
///     a spreading fire, which ends by its own smoke, also in the open.
/// </summary>
internal static class BuildingDust
{
    private const float CoverSeconds = 10f;
    private const int MostFires = 1000;
    private const float SmokeReach = 10f;
    private static readonly ParticleShare Particles = new(Fewer.SmokeShare);
    private static readonly Dictionary<int, (bool Open, float Until, long Puffs)> Fires = new();

    /// <summary>The dust of every building piece the game knows, once per world.</summary>
    internal static void Thin()
    {
        Forget();
        var effects = new HashSet<GameObject>();
        foreach (GameObject prefab in ZNetScene.instance.m_prefabs)
        {
            Collect(effects, prefab == null ? null : prefab.GetComponent<Piece>()?.m_placeEffect);
            Collect(effects, prefab == null ? null : prefab.GetComponent<WearNTear>()?.m_destroyedEffect);
        }

        int thinned = 0;
        foreach (GameObject effect in effects)
        {
            thinned += Particles.Thin(effect);
        }

        ModLog.Info($"Less building dust: {thinned} particle effect(s) of {effects.Count} building effects");
    }

    internal static void Forget()
    {
        ModLog.Verbose($"BuildingDust.Forget: {Fires.Count} fire(s)");
        Fires.Clear();
        Particles.Restore();
    }

    /// <summary>
    ///     May this puff of smoke be left out? Expected outcome: never for a fire where smoke can gather, and never
    ///     when something blocks the smoke, so that the game notices it.
    /// </summary>
    internal static bool MayLeaveOut(SmokeSpawner fire, float now)
    {
        int id = fire.GetInstanceID();
        if (!Fires.TryGetValue(id, out (bool Open, float Until, long Puffs) state) || now >= state.Until)
        {
            Cover.GetCoverForPoint(fire.transform.position, out float cover, out bool underRoof);
            state = (Fewer.IsOpen(underRoof, cover), now + CoverSeconds, state.Puffs);
        }

        if (Fires.Count >= MostFires)
        {
            Fires.Clear();
        }

        Fires[id] = (state.Open, state.Until, state.Puffs + 1L);
        bool leaveOut = state.Open && !Fewer.IsKept(state.Puffs) && !IsBlocked(fire) && !Spreads(fire);
        GameplayFeature.Dust.Counter.Count(!leaveOut);
        if (RuleLog.Due("BuildingDust.MayLeaveOut", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BuildingDust.MayLeaveOut", RuleLog.DetailSeconds,
                $"BuildingDust.MayLeaveOut: {fire.name}, open={state.Open}, returns {leaveOut}");
        }

        return leaveOut;
    }

    // spreading fires look for smoke right around them, whoever it is from
    private static bool Spreads(SmokeSpawner fire)
    {
        bool result = Fire.s_fires.Exists(one => one != null &&
                                                 Vector3.Distance(one.transform.position, fire.transform.position) <
                                                 SmokeReach);
        return RuleLog.Decision("BuildingDust.Spreads", result);
    }

    // the same test the game makes before every puff
    private static bool IsBlocked(SmokeSpawner fire)
    {
        bool result = Physics.CheckSphere(fire.transform.position, fire.m_testRadius, fire.m_testMask.value);
        return RuleLog.Decision("BuildingDust.IsBlocked", result);
    }

    private static void Collect(HashSet<GameObject> effects, EffectList list)
    {
        if (list != null)
        {
            foreach (EffectList.EffectData effect in list.m_effectPrefabs)
            {
                if (effect.m_prefab != null)
                {
                    effects.Add(effect.m_prefab);
                }
            }
        }

        if (RuleLog.Due("BuildingDust.Collect", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BuildingDust.Collect", RuleLog.DetailSeconds, $"BuildingDust.Collect: {effects.Count} now");
        }
    }
}
