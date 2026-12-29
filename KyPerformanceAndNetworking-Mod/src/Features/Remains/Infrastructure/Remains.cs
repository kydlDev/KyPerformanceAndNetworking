// Remains.cs - Far graves have no shadow, sparks or name, and only the nearest bodies of others are drawn (CRW-08).

// kydl:read-only-observer - only the picture is another one; loot, times and owners stay as in the game.

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Remains.Domain;
using UnityEngine;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Features.Remains.Infrastructure;

/// <summary>
///     Far graves have no shadow, sparks or name, and only the nearest bodies of others are drawn (CRW-08). A body
///     still disappears at its time and leaves its loot. The own grave always looks as in the game.
/// </summary>
internal static class Remains
{
    private const float LookSeconds = 0.5f;
    private static readonly List<TombStone> Graves = new();
    private static readonly List<Ragdoll> Bodies = new();
    private static readonly HashSet<Ragdoll> Hidden = new();
    private static float _next;

    internal static void Add(TombStone grave)
    {
        Graves.Add(grave);
        ModLog.Verbose($"Remains.Add: grave {Graves.Count}");
    }

    internal static void Add(Ragdoll body)
    {
        Bodies.Add(body);
        ModLog.Verbose($"Remains.Add: body {Bodies.Count}");
    }

    internal static void Round(float now)
    {
        Camera camera = Utils.GetMainCamera();
        if (camera != null && now >= _next)
        {
            _next = now + LookSeconds;
            Graves.RemoveAll(one => one == null);
            Bodies.RemoveAll(one => one == null);
            Hidden.RemoveWhere(one => one == null);
            Look(camera.transform.position);
        }

        RemainsFeature.Rest.Counter.Count(Hidden.Count > 0);
        if (RuleLog.Due("Remains.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Remains.Round", RuleLog.DetailSeconds,
                $"Remains.Round: {Graves.Count} grave(s), {Hidden.Count} of {Bodies.Count} bodies not drawn");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"Remains.Forget: {Graves.Count} grave(s), {Hidden.Count} hidden");
        foreach (TombStone one in Graves.Where(one => one != null))
        {
            Dress(one, true, true, true);
        }

        foreach (Ragdoll one in Hidden.Where(one => one != null).ToList())
        {
            Hide(one, false);
        }

        Graves.Clear();
        Bodies.Clear();
        Hidden.Clear();
    }

    private static void Look(Vector3 eye)
    {
        string me = Player.m_localPlayer == null ? string.Empty : Player.m_localPlayer.GetPlayerName();
        var graves = Graves.Select(one => (one, Vector3.Distance(one.transform.position, eye))).ToList();
        HashSet<TombStone> named = CrowdLimits.Of(graves, CrowdLimits.Names, CrowdLimits.NameMetres);
        foreach ((TombStone one, float metres) in graves)
        {
            bool own = one.GetOwnerName() == me;
            Dress(one, own || metres < CrowdLimits.ShadowMetres, own || metres < CrowdLimits.SparkMetres,
                own || named.Contains(one));
        }

        HashSet<Ragdoll> drawn = CrowdLimits.Of(
            Bodies.Select(one => (one, Vector3.Distance(one.GetAverageBodyPosition(), eye))), CrowdLimits.Bodies,
            CrowdLimits.BodyMetres);
        foreach (Ragdoll one in Bodies.Where(one => drawn.Contains(one) == Hidden.Contains(one)))
        {
            Hide(one, !drawn.Contains(one));
        }

        RuleLog.Decision("Remains.Look", drawn.Count);
    }

    private static void Dress(TombStone grave, bool shadow, bool sparks, bool named)
    {
        foreach (MeshRenderer one in grave.GetComponentsInChildren<MeshRenderer>())
        {
            one.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        foreach (ParticleSystemRenderer one in grave.GetComponentsInChildren<ParticleSystemRenderer>())
        {
            one.enabled = sparks;
        }

        if (grave.m_worldText != null)
        {
            grave.m_worldText.enabled = named;
        }

        RuleLog.Decision("Remains.Dress", shadow);
    }

    // whoever runs a body needs it to fall, because the loot appears where it lies
    private static void Hide(Ragdoll body, bool hides)
    {
        bool ours = body.TryGetComponent(out ZNetView view) && view.IsValid() && view.IsOwner();
        foreach (Renderer one in body.GetComponentsInChildren<Renderer>())
        {
            one.forceRenderingOff = hides;
        }

        foreach (Rigidbody one in body.GetComponentsInChildren<Rigidbody>())
        {
            one.isKinematic = hides && !ours;
        }

        bool changed = hides ? Hidden.Add(body) : Hidden.Remove(body);
        RuleLog.Decision("Remains.Hide", changed);
    }
}
