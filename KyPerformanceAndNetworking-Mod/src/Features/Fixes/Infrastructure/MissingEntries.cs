// MissingEntries.cs - Empty entries in the lists of recipes, pieces, creatures and raids are left out (FIX-09).

// kydl:read-only-observer - it looks at lists of what may appear; no creature is touched.

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

/// <summary>
///     Empty entries in the lists of recipes, pieces, creatures and raids are left out (FIX-09). They come from a mod
///     that is broken or for another version of the game, and the game stops with an error in the middle of a list: no
///     recipes at a workbench, no build menu, no creatures in a whole area. Looked at once when a world begins; only
///     the lists in memory change.
/// </summary>
internal static class MissingEntries
{
    internal static void Clean()
    {
        var gone = new List<string>();
        ObjectDB items = ObjectDB.instance;
        Drop(items.m_recipes, one => one == null, "recipes", gone);
        foreach (Recipe recipe in items.m_recipes)
        {
            CleanRecipe(recipe, gone);
        }

        foreach (PieceTable table in items.m_items.Where(one => one != null).Select(TableOf).Where(one => one != null)
                     .Distinct())
        {
            Drop(table.m_pieces, one => one == null, $"pieces of {table.name}", gone);
        }

        foreach (SpawnSystemList list in Resources.FindObjectsOfTypeAll<SpawnSystemList>())
        {
            Drop(list.m_spawners, one => one == null || one.m_prefab == null, $"creatures of {list.name}", gone);
        }

        foreach (RandomEvent raid in RandEventSystem.instance == null
                     ? new List<RandomEvent>()
                     : RandEventSystem.instance.m_events)
        {
            Drop(raid.m_spawn, one => one == null || one.m_prefab == null, $"creatures of the raid " +
                                                                           $"{raid.m_name}", gone);
        }

        if (gone.Count > 0)
        {
            ModLog.Warn($"Another mod left empty entries in lists of the game. They are left out: " +
                        $"{string.Join(", ", gone)}.");
        }

        WorldFixes.Effects.Counter.Count(gone.Count > 0);
        ModLog.Verbose($"MissingEntries.Clean: {items.m_recipes.Count} recipe(s), {gone.Count} list(s) changed");
    }

    // a recipe without one of its materials could be made for nothing, so it goes as a whole
    private static void CleanRecipe(Recipe recipe, List<string> gone)
    {
        bool broken = recipe.m_resources != null &&
                      Array.Exists(recipe.m_resources, one => one == null || one.m_resItem == null);
        if (broken)
        {
            recipe.m_enabled = false;
            recipe.m_resources = recipe.m_resources.Where(one => one != null && one.m_resItem != null).ToArray();
            gone.Add($"recipe {recipe.name}");
        }

        if (RuleLog.Due("MissingEntries.CleanRecipe", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MissingEntries.CleanRecipe", RuleLog.DetailSeconds,
                $"MissingEntries.CleanRecipe: {recipe.name}, broken={broken}");
        }
    }

    private static PieceTable TableOf(GameObject item)
    {
        ItemDrop drop = item.GetComponent<ItemDrop>();
        return RuleLog.Decision("MissingEntries.TableOf", drop == null ? null : drop.m_itemData.m_shared.m_buildPieces);
    }

    private static void Drop<T>(List<T> list, Predicate<T> empty, string name, List<string> gone)
    {
        int count = list == null ? 0 : list.RemoveAll(empty);
        if (count > 0)
        {
            gone.Add($"{count} of the {name}");
        }

        if (RuleLog.Due("MissingEntries.Drop", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MissingEntries.Drop", RuleLog.DetailSeconds, $"MissingEntries.Drop: {name}, {count}");
        }
    }
}
