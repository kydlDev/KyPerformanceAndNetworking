// EquipmentSums.cs - What worn things change is added up without looking up each field by its name (SIM-38).

// kydl:read-only-observer - it reads what the player wears and drives nobody.

using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Features.Figures.Infrastructure;

/// <summary>
///     What worn things change is added up without looking up each field by its name (SIM-38). In every physics step
///     the game reads eleven numbers of up to eight worn things in the slowest way there is, and each one leaves
///     garbage. The numbers are still read every time, because other mods change them while the thing is worn.
/// </summary>
internal static class EquipmentSums
{
    // in the order of the game: added up in another one, the last digit could differ
    private static readonly AccessTools.FieldRef<Humanoid, ItemDrop.ItemData>[] Worn =
        new[]
        {
            "m_rightItem", "m_leftItem", "m_chestItem", "m_legItem", "m_helmetItem", "m_shoulderItem", "m_utilityItem",
            "m_trinketItem"
        }.Select(name => AccessTools.FieldRefAccess<Humanoid, ItemDrop.ItemData>(name)).ToArray();

    private static FieldInfo[] _fields;
    private static AccessTools.FieldRef<ItemDrop.ItemData.SharedData, float>[] _numbers;

    /// <summary>Expected outcome: true when all sums are in "values"; false when the game has to do it.</summary>
    /// <param name="player">Who wears the things.</param>
    /// <param name="fields">The numbers the game adds up; another mod may have added some.</param>
    /// <param name="values">One sum for each of them.</param>
    internal static bool Fill(Player player, FieldInfo[] fields, float[] values)
    {
        if (!ReferenceEquals(fields, _fields))
        {
            Learn(fields);
        }

        bool fills = _numbers != null && values != null && values.Length == _numbers.Length;
        for (int i = 0; fills && i < values.Length; i++)
        {
            values[i] = Sum(player, _numbers[i]);
        }

        if (RuleLog.Due("EquipmentSums.Fill", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EquipmentSums.Fill", RuleLog.DetailSeconds, $"EquipmentSums.Fill: {values?.Length} " +
                                                                       $"sum(s), returns {fills}");
        }

        return fills;
    }

    private static float Sum(Player player, AccessTools.FieldRef<ItemDrop.ItemData.SharedData, float> number)
    {
        float sum = 0f;
        foreach (AccessTools.FieldRef<Humanoid, ItemDrop.ItemData> place in Worn)
        {
            ItemDrop.ItemData thing = place(player);
            if (thing != null)
            {
                sum += number(thing.m_shared);
            }
        }

        if (RuleLog.Due("EquipmentSums.Sum", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EquipmentSums.Sum", RuleLog.DetailSeconds, $"EquipmentSums.Sum: returns {sum:0.000}");
        }

        return sum;
    }

    private static void Learn(FieldInfo[] fields)
    {
        _fields = fields;
        bool usual = fields != null && fields.All(one => one != null && one.FieldType == typeof(float));
        _numbers = usual
            ? fields.Select(AccessTools.FieldRefAccess<ItemDrop.ItemData.SharedData, float>).ToArray()
            : null;
        ModLog.Verbose($"EquipmentSums.Learn: {fields?.Length} number(s), usual={usual}");
    }
}
