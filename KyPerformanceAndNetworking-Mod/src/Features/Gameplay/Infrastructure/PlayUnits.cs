// PlayUnits.cs - Changes of how the game plays.

using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

/// <summary>Changes of how the game plays.</summary>
internal static class PlayUnits
{
    /// <summary>OPT-01: a love potion attracts its creature.</summary>
    internal static FeatureUnit Potion { get; } = FeatureUnits.Make("OPT-01", () => { },
        new HarmonyPatchPart("OPT-01", typeof(LureNoticePatch), "love potions do not attract", "SpawnSystem.UpdateSpa" +
            "wning"),
        new HarmonyPatchPart("OPT-01", typeof(LureSpawnPatch), "love potions do not attract",
            "SpawnSystem.UpdateSpawnList"));

    /// <summary>OPT-02: no fish beyond the world edge.</summary>
    internal static FeatureUnit Fish { get; } = FeatureUnits.Make("OPT-02", () => { },
        new HarmonyPatchPart("OPT-02", typeof(FishAtEdgePatch), "fish appear beyond the world edge",
            "SpawnSystem.IsSpawnPointGood"));

    /// <summary>OPT-03: a new tame animal no longer guards its old place.</summary>
    internal static FeatureUnit Home { get; } = FeatureUnits.Make("OPT-03", () => { },
        new HarmonyPatchPart("OPT-03", typeof(TameHomePatch), "new tames walk back to their old place",
            "MonsterAI.MakeTame"));

    /// <summary>EXT-04: sails pull stronger.</summary>
    internal static FeatureUnit Ships { get; } = FeatureUnits.Make("EXT-04", FastSails.Forget,
        new HarmonyPatchPart("EXT-04", typeof(FastSailsPatch), "ships are as fast as in the game", "Ship.GetSailForc" +
            "e"));

    /// <summary>OPT-05: crops go into the inventory.</summary>
    internal static FeatureUnit Harvest { get; } = FeatureUnits.Make("OPT-05", CropPickup.Forget,
        new ListenerPart("Picks", () =>
        {
            Picks.Begins += CropPickup.Begin;
            Picks.Ends += CropPickup.Forget;
        }, () =>
        {
            Picks.Begins -= CropPickup.Begin;
            Picks.Ends -= CropPickup.Forget;
        }),
        new HarmonyPatchPart("OPT-05", typeof(CropDropPatch), "crops fall to the ground", "Pickable.Drop"));

    /// <summary>FIX-24: raids end on time and stay in their area.</summary>
    internal static FeatureUnit Raids { get; } = FeatureUnits.Make("FIX-24", () => { },
        new HarmonyPatchPart("FIX-24", typeof(RaidClockPatch), "raids wait for the players to come back",
            "RandomEvent.Update"),
        new HarmonyPatchPart("FIX-24", typeof(RaidSpawnPatch), "raid creatures also appear outside the raid",
            "SpawnSystem.FindBaseSpawnPoint"));

    /// <summary>OWN-12: blocks and dodges count when the blow was dealt.</summary>
    internal static FeatureUnit Defence { get; } = FeatureUnits.Make("OWN-12", FairDefence.Forget,
        new ListenerPart("Blows", () =>
        {
            FeatureBook.Listen(FairDefence.Round);
            UnknownAttackerPatch.Arrives += FairDefence.Arrives;
            UnknownAttackerPatch.Judged += FairDefence.Judged;
        }, () =>
        {
            FeatureBook.Quit(FairDefence.Round);
            UnknownAttackerPatch.Arrives -= FairDefence.Arrives;
            UnknownAttackerPatch.Judged -= FairDefence.Judged;
        }),
        new HarmonyPatchPart("OWN-12", typeof(LateHitPatch), "a dodge in time can count as too early",
            "Player.IsDodgeInvincible"),
        new HarmonyPatchPart("OWN-12", typeof(LateBlockPatch), "a parry in time can count as a late block",
            "Humanoid.BlockAttack"));

    /// <summary>FIX-21: magic shields lose only what hurts, and the caster gets the skill.</summary>
    internal static FeatureUnit Shields { get; } = FeatureUnits.Make("FIX-21", ShieldCasters.Forget,
        new HarmonyPatchPart("FIX-21", typeof(ShieldLossPatch), "axes and pickaxes wear shields down faster",
            "SE_Shield.OnDamaged"),
        new HarmonyPatchPart("FIX-21", typeof(ShieldCasterPatch), "the one who wears a shield gets the skill",
            "StatusEffect.SetAttacker"),
        new HarmonyPatchPart("FIX-21", typeof(ShieldBreakPatch), "the one who wears a shield gets the skill",
            "SE_Shield.IsDone"));
}
