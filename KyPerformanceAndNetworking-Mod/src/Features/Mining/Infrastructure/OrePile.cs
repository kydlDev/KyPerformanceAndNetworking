// OrePile.cs - The ore of all parts that break in a frame lies there as few stacks (EXT-02).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Mining.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Mining.Infrastructure;

/// <summary>
///     The ore of all parts that break in a frame lies there as few stacks (EXT-02). It is put down in the same frame,
///     so nothing is lost when the game ends in between.
/// </summary>
internal static class OrePile
{
    private const float Scatter = 0.3f;
    private static readonly Dictionary<GameObject, int> Ore = new();

    /// <summary>What a part would drop. Expected outcome: an empty list for the game, the ore is on the pile.</summary>
    internal static List<GameObject> Take(List<GameObject> drops)
    {
        foreach (GameObject drop in drops)
        {
            Ore.TryGetValue(drop, out int before);
            Ore[drop] = before + 1;
        }

        ModLog.Verbose($"OrePile.Take: {drops.Count} piece(s), returns nothing for the game");
        return new List<GameObject>();
    }

    /// <param name="place">Where the ore appears.</param>
    /// <param name="cheated">The game's own mark for tools that were not earned.</param>
    internal static void PutDown(Vector3 place, bool cheated)
    {
        foreach (KeyValuePair<GameObject, int> one in Ore.ToList())
        {
            ItemDrop item = one.Key.GetComponent<ItemDrop>();
            int most = item == null ? 1 : item.m_itemData.m_shared.m_maxStackSize;
            foreach (int amount in OreStacks.Of(one.Value, most))
            {
                PutDown(one.Key, amount, place, cheated);
            }
        }

        ModLog.Verbose($"OrePile.PutDown: {Ore.Count} kind(s) at {place}");
        Ore.Clear();
    }

    private static void PutDown(GameObject prefab, int amount, Vector3 place, bool cheated)
    {
        GameObject made = Object.Instantiate(prefab, place + Random.insideUnitSphere * Scatter, Quaternion.identity);
        ItemDrop.OnCreateNew(made, cheated);
        if (amount > 1)
        {
            made.GetComponent<ItemDrop>().SetStack(amount);
        }

        ModLog.Verbose($"OrePile.PutDown: {amount} {prefab.name}");
    }
}
