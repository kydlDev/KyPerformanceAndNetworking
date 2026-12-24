// Lures.cs - Which love potions work near an area, and what may appear there because of them (OPT-01).

using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Gameplay.Domain;

namespace KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

/// <summary>
///     Which love potions work near an area, and what may appear there because of them (OPT-01). The potion's values
///     are still in the game, but its spawning no longer reads them. Other PCs do not see a player's effects, so each
///     player writes his potion into his own record, where the PC that takes care of the area reads it.
/// </summary>
internal static class Lures
{
    private static readonly int Key = $"{nameof(KyPerformanceAndNetworking)}_potion".GetStableHashCode();

    /// <summary>Writes the potion of this PC's player into his record, when it changed.</summary>
    internal static void Publish()
    {
        Player self = Player.m_localPlayer;
        ZDO record = self == null ? null : RecordOf(self);
        int potion = record == null ? 0 : PotionOf(self);
        if (record != null && record.GetInt(Key) != potion)
        {
            record.Set(Key, potion);
            ModLog.Verbose($"Lures.Publish: potion now {potion}");
        }

        if (RuleLog.Due("Lures.Publish", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Lures.Publish", RuleLog.DetailSeconds, $"Lures.Publish: potion={potion}");
        }
    }

    /// <summary>
    ///     The list of what may appear, changed for the creatures a potion attracts. Expected outcome: the list itself
    ///     when no potion works; the game's own entries are never changed.
    /// </summary>
    internal static List<SpawnSystem.SpawnData> Attracted(List<SpawnSystem.SpawnData> usual, List<Player> near)
    {
        List<SpawnSystem.SpawnData> result = usual;
        foreach (Player player in near)
        {
            SE_Stats potion = ServerChoice.Allows ? PotionNear(player) : null;
            if (potion != null)
            {
                result = result.ConvertAll(entry =>
                    entry.m_prefab != null && entry.m_prefab.name == potion.m_pheromoneTarget.name
                        ? With(entry, potion)
                        : entry);
            }
        }

        if (RuleLog.Due("Lures.Attracted", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Lures.Attracted", RuleLog.DetailSeconds,
                $"Lures.Attracted: {usual.Count} kind(s), players near={near.Count}, changed={result != usual}");
        }

        return result;
    }

    private static ZDO RecordOf(Player player)
    {
        return RuleLog.Decision("Lures.RecordOf", player.GetComponent<ZNetView>().GetZDO());
    }

    private static int PotionOf(Player self)
    {
        int potion = 0;
        foreach (StatusEffect effect in self.GetSEMan().GetStatusEffects())
        {
            potion = effect is SE_Stats stats && stats.m_pheromoneTarget != null ? effect.NameHash() : potion;
        }

        if (RuleLog.Due("Lures.PotionOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Lures.PotionOf", RuleLog.DetailSeconds, $"Lures.PotionOf: returns {potion}");
        }

        return potion;
    }

    private static SE_Stats PotionNear(Player player)
    {
        ZDO record = RecordOf(player);
        int potion = record == null ? 0 : record.GetInt(Key);
        SE_Stats effect = potion == 0 ? null : ObjectDB.instance.GetStatusEffect(potion) as SE_Stats;
        SE_Stats found = effect != null && effect.m_pheromoneTarget != null ? effect : null;
        if (RuleLog.Due("Lures.PotionNear", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Lures.PotionNear", RuleLog.DetailSeconds,
                $"Lures.PotionNear: potion={potion}, returns {(found == null ? "<none>" : found.name)}");
        }

        return found;
    }

    private static SpawnSystem.SpawnData With(SpawnSystem.SpawnData usual, SE_Stats potion)
    {
        SpawnSystem.SpawnData changed = usual.Clone();
        changed.m_spawnChance = LureRules.SpawnChance(usual.m_spawnChance, potion.m_pheromoneSpawnChanceOverride);
        changed.m_maxSpawned = LureRules.MostAtOnce(usual.m_maxSpawned, potion.m_pheromoneMaxInstanceOverride);
        changed.m_minLevel = LureRules.LowestLevel(usual.m_minLevel, potion.m_pheromoneSpawnMinLevel);
        changed.m_maxLevel = LureRules.LowestLevel(usual.m_maxLevel, changed.m_minLevel);
        changed.m_overrideLevelupChance =
            LureRules.LevelUpChance(usual.m_overrideLevelupChance, potion.m_pheromoneLevelUpMultiplier);
        GameplayFeature.Potion.Counter.Count(true);
        ModLog.Verbose($"Lures.With: {usual.m_prefab.name} chance {usual.m_spawnChance} -> {changed.m_spawnChance}, " +
                       $"most {usual.m_maxSpawned} -> {changed.m_maxSpawned}, level from {changed.m_minLevel}");
        return changed;
    }
}
