// LureRules.cs - What a love potion changes for the creature it attracts (OPT-01).

using System;

namespace KyPerformanceAndNetworking.Features.Gameplay.Domain;

/// <summary>What a love potion changes for the creature it attracts (OPT-01). It never makes a creature
/// rarer.</summary>
internal static class LureRules
{
    // what the game uses for a creature without a chance of its own
    private const float UsualLevelUpChance = 10f;

    internal static float SpawnChance(float usual, float potion) => Math.Max(usual, potion);

    internal static int MostAtOnce(int usual, int potion) => Math.Max(usual, potion);

    internal static int LowestLevel(int usual, int potion) => Math.Max(usual, potion);

    /// <summary>Expected outcome: the creature's own chance when the potion has no factor.</summary>
    internal static float LevelUpChance(float usual, float factor) =>
        ChangesLevels(factor) ? Own(usual) * factor : usual;

    private static bool ChangesLevels(float factor) => factor > 0f && Math.Abs(factor - 1f) > 0.001f;

    private static float Own(float usual) => usual > 0f ? usual : UsualLevelUpChance;
}
