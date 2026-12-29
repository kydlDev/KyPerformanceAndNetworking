// VillageTestHooks.cs - the DrakesTestLab hooks for pictures and measurements of buildings drawn as blocks.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using KydlCore.Common;
using KyPerformanceAndNetworking.Bootstrap;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using UnityEngine;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks for pictures and measurements of buildings drawn as blocks: fields of every kind of piece,
///     new and worn, at a chosen distance.
/// </summary>
internal static class VillageTestHooks
{
    private const int Columns = 4, Rows = 4, PerLevel = 9;
    private const float Step = 2.05f, Field = 9f, Level = 9.5f;
    private const float FirstLevel = 3f, Storey = 2.1f, HalfBroken = 0.5f, Worn = 0.8f;
    private const int WornColumn = 2;

    private static float _usualBias;

    private static readonly string[] Kinds =
    {
        "woodwall", "wood_wall_half", "wood_floor", "wood_roof", "wood_roof_45", "wood_wall_log_4x0.5", "wood_beam",
        "darkwood_roof", "darkwood_beam", "stone_wall_2x1", "stone_wall_4x2", "stone_floor_2x2", "stone_arch",
        "blackmarble_2x2x2", "blackmarble_floor", "Piece_grausten_wall_2x2", "ashwood_wall_2x2", "woodiron_beam",
        "Piece_grausten_pillarbase_small", "Piece_grausten_pillarbeam_small", "Piece_grausten_pillar_arch_small",
        "Piece_grausten_pillarbase_tapered", "Piece_grausten_floor_2x2", "Piece_grausten_wall_arch",
        "piece_grausten_roof_45", "crystal_wall_1x1", "piece_dvergr_metal_wall_2x2"
    };

    /// Fields of every kind of piece in two levels, so far away from the player. Returns which kinds there are.
    [TestHook("KyPerformanceAndNetworking.village")]
    private static string Village(float distance)
    {
        Vector3 from = SceneTestHooks.PlaceHere();
        float ground = ZoneSystem.instance.GetGroundHeight(from);
        var made = new List<string>();
        for (int kind = 0; kind < Kinds.Length; kind++)
        {
            if (ZNetScene.instance.GetPrefab(Kinds[kind]) != null)
            {
                float left = (kind % PerLevel - PerLevel / 2f) * Field;
                Fill(Kinds[kind], from + new Vector3(left, 0f, distance),
                    ground + FirstLevel + kind / PerLevel * Level);
                made.Add(Kinds[kind]);
            }
        }

        string text = $"{made.Count} of {Kinds.Length} kinds: {string.Join(", ", made)}";
        ModLog.Info($"VillageTestHooks.Village: {text}");
        return text;
    }

    /// Which kinds of building pieces of the game may be in a block, and why not. Writes a list and returns the counts.
    [TestHook("KyPerformanceAndNetworking.blockKinds")]
    private static string BlockKinds()
    {
        var lines = ZNetScene.instance.m_prefabs
            .Where(one => one != null && one.GetComponent<Piece>() != null && one.GetComponent<WearNTear>() != null)
            .OrderBy(one => one.name).Select(one => $"{one.name};{Reasons(one)}").ToList();
        string folder = Path.Combine(Paths.CachePath, Plugin.ModName);
        Directory.CreateDirectory(folder);
        File.WriteAllLines(Path.Combine(folder, "blockkinds.csv"), lines.ToArray());
        string text = $"{lines.Count(line => line.EndsWith(";"))} of {lines.Count} kinds of pieces may be in a block";
        ModLog.Info($"VillageTestHooks.BlockKinds: {text}");
        return text;
    }

    /// What do the random looks of a stone change, and what can its shader do? The log has the list.
    [TestHook("KyPerformanceAndNetworking.randomLooks")]
    private static string RandomLooks()
    {
        var kinds = ZNetScene.instance.m_prefabs.Where(one => one != null)
            .SelectMany(one => one.GetComponentsInChildren<RandomMaterialValues>(true)).ToList();
        kinds.ForEach(one => ModLog.Info($"RandomLooks: {one.name}: " + string.Join("; ",
            one.m_vectorProperties.Select(value =>
                $"{string.Join(" ", value.m_propertyNames)} {value.m_minimum:R} to {value.m_maximum:R}"))));
        var materials = kinds.SelectMany(one => one.GetComponentsInChildren<MeshRenderer>(true))
            .SelectMany(one => one.sharedMaterials).Where(one => one != null).Distinct().ToList();
        materials.ForEach(one => ModLog.Info($"RandomLooks material: {one.name}, {one.shader.name}, " +
                                             $"copies={one.enableInstancing}, {string.Join(" ", one.shaderKeywords)}"));
        foreach (Material one in materials.GroupBy(one => one.shader).Select(group => group.First()))
        {
            IEnumerable<string> texts = Enumerable.Range(0, one.shader.GetPropertyCount()).Select(i =>
                $"{one.shader.GetPropertyName(i)} ({one.shader.GetPropertyDescription(i)}) = {Value(one, i)}");
            ModLog.Info($"RandomLooks shader: {one.shader.name}, words: " +
                        $"{string.Join(" ", one.shader.keywordSpace.keywordNames)}, {string.Join(", ", texts)}");
        }

        return $"{kinds.Count} kinds, {materials.Count} materials";
    }

    private static string Value(Material material, int i)
    {
        int id = material.shader.GetPropertyNameId(i);
        return material.shader.GetPropertyType(i) switch
        {
            ShaderPropertyType.Color or ShaderPropertyType.Vector => material.GetVector(id).ToString("R"),
            ShaderPropertyType.Texture => material.GetTexture(id) is { } texture ? texture.name : "none",
            ShaderPropertyType.Int => material.GetInteger(id).ToString(),
            _ => material.GetFloat(id).ToString("R")
        };
    }

    /// The game shows its finest models at any distance; 0 is the usual setting again. Returns the setting.
    [TestHook("KyPerformanceAndNetworking.finestModels")]
    private static string FinestModels(float bias)
    {
        _usualBias = _usualBias > 0f ? _usualBias : QualitySettings.lodBias;
        QualitySettings.lodBias = bias > 0f ? bias : _usualBias;
        return $"bias {QualitySettings.lodBias}";
    }

    /// Blocks near the player too, or only the far ones as before. Returns what was asked for.
    [TestHook("KyPerformanceAndNetworking.blocksNear")]
    private static bool BlocksNear(bool near)
    {
        CellRules.BeginAt(CellRules.UsualFar, near);
        FarBuildings.Forget();
        return near;
    }

    /// What is in the blocks: still parts of furniture too, and one shadow model for all solid materials. Returns both.
    [TestHook("KyPerformanceAndNetworking.blocksAs")]
    private static string BlocksAs(bool furniture, bool oneShadow)
    {
        PieceParts.FurnitureToo = furniture;
        BlockGroups.OneShadow = oneShadow;
        FarBuildings.Forget();
        string result = $"furniture={furniture}, one shadow={oneShadow}";
        ModLog.Info($"VillageTestHooks.BlocksAs: {result}");
        return result;
    }

    /// Shadows of the blocks from the simplest models of their pieces, or from the drawn ones as before. Returns which.
    [TestHook("KyPerformanceAndNetworking.simpleShadows")]
    private static bool SimpleShadows(bool simple)
    {
        ShadowSteps.Simple = simple;
        FarBuildings.Forget();
        ModLog.Info($"VillageTestHooks.SimpleShadows: {simple}");
        return simple;
    }

    /// The blocks begin at another distance; 0 is the usual one. Returns the distance.
    [TestHook("KyPerformanceAndNetworking.blocksFrom")]
    private static float BlocksFrom(float metres)
    {
        CellRules.BeginAt(metres > 0f ? metres : CellRules.UsualFar, false);
        FarBuildings.Forget();
        return CellRules.Far;
    }

    /// The player stands on the roof in the middle of the big base. Returns whether the way there began.
    [TestHook("KyPerformanceAndNetworking.onRoof")]
    private static bool OnRoof(int side, int storeys)
    {
        Vector3 at = Player.m_localPlayer.transform.position + new Vector3(0f, 0f, 8f + side);
        at.y = ZoneSystem.instance.GetGroundHeight(at) + storeys * Storey + 1f;
        return Player.m_localPlayer.TeleportTo(at, Quaternion.identity, false);
    }

    private static string Reasons(GameObject piece)
    {
        IEnumerable<string> parts = piece.GetComponentsInChildren<Component>(true)
            .Where(one => one != null && !PieceKinds.IsKnown(one))
            .Select(one => one.GetType().Name);

        // the snow on a piece is there but off until it snows
        IEnumerable<string> looks = piece.GetComponentsInChildren<MeshRenderer>(true)
            .Where(one => one.gameObject.activeSelf)
            .SelectMany(one => one.sharedMaterials)
            .Where(one => one != null && !PieceMaterials.IsPieceMaterial(one))
            .Select(one => $"{one.shader.name} {one.renderQueue}");
        return string.Join(", ", parts.Concat(looks).Distinct());
    }

    // every third column is worn, the one after it broken
    private static void Fill(string prefab, Vector3 corner, float height)
    {
        for (int i = 0; i < Columns * Rows; i++)
        {
            int column = i % Columns;
            Vector3 at = corner + new Vector3(column * Step, 0f, 0f);
            GameObject piece = SceneTestHooks.Put(prefab, at, height + i / Columns * Step, 1, 0);
            WearNTear wear = piece.GetComponent<WearNTear>();

            // nothing carries it
            wear.m_noSupportWear = false;
            if (column >= WornColumn)
            {
                wear.ApplyDamage(wear.m_health * (column == WornColumn ? HalfBroken : Worn));
            }
        }
    }
}
