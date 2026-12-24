// EqualThings.cs - Equal trees, rocks and bushes are drawn in one go (REN-03).
// kydl:read-only-observer - only asks whether a prefab is a creature, to leave it out

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Equal trees, rocks and bushes are drawn in one go (REN-03). The engine can do that by itself when their material
///     allows it, with the game's own shader, so wind, snow and fading stay right for each of them, and one that is
///     felled or picked is simply not there any more. Some materials of the game have it switched off. Joining them
///     into one model as with buildings would move a whole wood like a single tree.
/// </summary>
internal static class EqualThings
{
    private const string Together = "INSTANCING_ON";
    private static readonly HashSet<Material> Switched = new();

    /// <summary>Once in every world: looks at everything that grows or lies around.</summary>
    internal static void Allow()
    {
        Forget();
        bool can = SystemInfo.supportsInstancing && ZNetScene.instance != null;
        List<Material> all = can
            ? ZNetScene.instance.m_prefabs.Where(IsNature)
                .SelectMany(thing => thing.GetComponentsInChildren<MeshRenderer>(true))
                .SelectMany(part => part.sharedMaterials).Where(material => material != null).Distinct().ToList()
            : new List<Material>();
        var single = all.Where(material => !material.enableInstancing).ToList();
        foreach (Material material in single.Where(Knows))
        {
            material.enableInstancing = true;
            Switched.Add(material);
        }

        DrawingFeature.Equal.Counter.Count(Switched.Count > 0);
        ModLog.Info($"Equal trees and rocks: {all.Count} material(s), {all.Count - single.Count} drew equal things " +
                    $"together already, {Switched.Count} do now, {single.Count - Switched.Count} cannot.");
    }

    internal static void Forget()
    {
        ModLog.Verbose($"EqualThings.Forget: {Switched.Count} material(s)");
        foreach (Material material in Switched.Where(material => material != null))
        {
            material.enableInstancing = false;
        }

        Switched.Clear();
    }

    // a shader without it would draw nothing, or everything in one place
    private static bool Knows(Material material)
    {
        bool result = material.shader != null && material.shader.isSupported &&
                      material.shader.keywordSpace.keywordNames.Contains(Together);
        return RuleLog.Decision("EqualThings.Knows", result);
    }

    private static bool IsNature(GameObject thing)
    {
        bool nature = thing != null && thing.GetComponent<Piece>() == null && thing.GetComponent<Character>() == null &&
                      thing.GetComponent<ItemDrop>() == null &&
                      (thing.GetComponent<TreeBase>() != null || thing.GetComponent<TreeLog>() != null ||
                       thing.GetComponent<Destructible>() != null || thing.GetComponent<Pickable>() != null ||
                       thing.GetComponent<MineRock>() != null || thing.GetComponent<MineRock5>() != null ||
                       thing.GetComponent<StaticPhysics>() != null);
        if (RuleLog.Due("EqualThings.IsNature", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EqualThings.IsNature", RuleLog.DetailSeconds, $"EqualThings.IsNature: returns {nature}");
        }

        return nature;
    }
}
