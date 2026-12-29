// GameplaySettings.cs - the player config entries of [Gameplay changes].

using BepInEx.Configuration;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Configuration;

/// <summary>
///     The settings of [Gameplay changes]: everything that changes how the game plays. All of it is off by default, and
///     nothing of it works before the checkbox above the category is on (D-020).
/// </summary>
internal static class GameplaySettings
{
    /// <summary>
    ///     The category of everything that changes how the game plays (user, 2026-12-24). All of it is off by default,
    ///     and nothing of it works before the player or admin ticked the first setting of it (D-020).
    /// </summary>
    internal const string Category = "Gameplay changes";

    private const int UsualGroundMetres = 32;

    internal static ConfigEntry<bool> GameplayUnderstood { get; private set; }

    internal static ConfigEntry<bool> QuickRoofProtection { get; private set; }

    internal static ConfigEntry<bool> SlowMotionInsteadOfFreezes { get; private set; }

    internal static ConfigEntry<bool> LovePotionAttracts { get; private set; }

    internal static ConfigEntry<bool> NoFishBeyondEdge { get; private set; }

    internal static ConfigEntry<bool> TamesForgetHome { get; private set; }

    internal static ConfigEntry<bool> HarvestIntoInventory { get; private set; }

    internal static ConfigEntry<bool> RaidsEndOnTime { get; private set; }

    internal static ConfigEntry<bool> MergeDroppedItems { get; private set; }

    internal static ConfigEntry<bool> KeepHighGround { get; private set; }

    internal static ConfigEntry<int> GroundMetres { get; private set; }

    internal static ConfigEntry<bool> CorrectFarMarks { get; private set; }

    internal static ConfigEntry<bool> LessSmokeAndDust { get; private set; }

    internal static ConfigEntry<bool> PlantsGiveNoLight { get; private set; }

    internal static ConfigEntry<bool> FairShields { get; private set; }

    internal static ConfigEntry<bool> FairDefence { get; private set; }

    internal static ConfigEntry<bool> FewerBees { get; private set; }

    internal static ConfigEntry<bool> FasterShips { get; private set; }

    /// The checkbox first: everything after it waits for it (D-020).
    internal static void Bind(ConfigFile c)
    {
        GameplayUnderstood = c.Bind(Category, SettingText.Understood, false, ConfigOrder.First(SettingText.Of(
            "The switch for this whole category: while it is off, nothing in it works, whatever is switched on " +
            "below. These settings change how the game plays or looks, so read the benefits and the side effects of " +
            "a setting before you use it. On a server an admin's checkbox counts for what the server decides, and " +
            "your own for changes on your PC.",
            "nobody gets a changed game by mistake.")));
        QuickRoofProtection = c.Bind(Category, "Roofs Protect Within Seconds", false, SettingText.ServerChange(
            "A new roof protects the pieces below it from rain within seconds, and a removed roof stops protecting " +
            "them just as fast. In the game it can take several minutes until that is noticed. Needs Enable Lighter " +
            "Building Checks.",
            "a new house stops rotting at once, and you see right away whether a roof covers what it should.",
            "when a roof breaks or is taken away, rain begins to damage the pieces below it sooner than in the game."));
        SlowMotionInsteadOfFreezes = c.Bind(
            Category, "Slow Motion Instead Of Freezes", false, SettingText.OwnChange(
                "For slow PCs that join other players: when the game stays below 20 FPS for a moment, movement and " +
                "physics on your PC run in slight slow motion until it has recovered. Does nothing on the server, " +
                "for a host, or in single player.",
                "a stutter ends sooner instead of getting worse and worse.",
                "for these seconds you, and the creatures your PC runs, move slower than everybody else, so in a " +
                "fight you hit and dodge later."));
        LovePotionAttracts = c.Bind(Category, "Love Potion Attracts Creatures", false, SettingText.ServerChange(
            "While a player's love potion works, the creature it is made for appears more often around him, as the " +
            "potion's own values say. Works for players who have this mod.",
            "the potion does what its values promise.",
            "more of these creatures than in the game, which can be dangerous near a base, and more of what they " +
            "drop."));
        NoFishBeyondEdge = c.Bind(Category, "No Fish Beyond The World Edge", false, SettingText.ServerChange(
            "No new fish appear at the very edge of the world, where they would swim out of it. Fish that are there " +
            "already stay.",
            "no fish that nobody can catch, and fewer objects in the world.",
            "the outermost water of the world has no new fish."));
        TamesForgetHome = c.Bind(
            Category, "Tamed Animals Forget Their Old Home", false, SettingText.ServerChange(
                "An animal you tame forgets the place it guarded in the wild. Animals that are tame already do so " +
                "when you order them to follow you.",
                "new tames stay where you lead them and also fight there.",
                "in the game some new tames walk back towards the place where you found them."));
        HarvestIntoInventory = c.Bind(
            Category, "Harvested Crops Go Into Inventory", false, SettingText.ServerChange(
                "Crops you harvest go straight into your inventory. What does not fit or is too heavy falls to the " +
                "ground. When another player's PC takes care of the area, they fall to the ground as usual.",
                "no picking up after a harvest, and far fewer objects on the ground in large fields.",
                "harvesting is quicker than in the game, your inventory fills up by itself, and nobody else can pick " +
                "up what you harvested."));
        RaidsEndOnTime = c.Bind(Category, "Raids End On Time", false, SettingText.ServerChange(
            "A raid ends when its time is over, also when all players ran away. In the game it waits for them to " +
            "come back. Raid creatures appear only inside the area of the raid.",
            "no raid that waits for you for hours, and none that spreads over the land around it.",
            "raids get easier: you can run away until the time is over, and then you miss what its creatures would " +
            "have dropped."));
        BindThings(c);
        BindLooks(c);
        ModLog.Verbose($"GameplaySettings.Bind: {c.Count} setting(s) bound so far");
    }

    private static void BindThings(ConfigFile c)
    {
        MergeDroppedItems = c.Bind(Category, "Merge Dropped Items", false, SettingText.ServerChange(
            "Equal items that lie within 4 meters of each other become one stack. The game itself does that only " +
            "with more than 200 items around.",
            "fewer objects after mining, woodcutting and raids, so more FPS and less network traffic, and less to " +
            "pick up.",
            "items you laid out next to each other, for decoration or to sort them, become one stack too, and an " +
            "item can jump up to 4 meters."));
        FairDefence = c.Bind(Category, "Fair Blocks And Dodges With Delay", false, SettingText.ServerChange(
            "When a creature that another player's PC runs hits you, its blow needs a moment to reach you. With this " +
            "on your block and your dodge are judged for the moment in which it struck, up to 0.2 seconds back. Only " +
            "for blows of creatures, never between players. Needs Enable Smoother Multiplayer.",
            "a parry or a dodge in time also counts with a slow connection.",
            "with a slow connection you can parry and dodge a little more than in the game."));
        FairShields = c.Bind(Category, "Fair Magic Shields", false, SettingText.ServerChange(
            "Magic shields, such as that of the Staff of Protection, lose only what would hurt you. In the game an " +
            "axe also takes its strength against wood off the shield, and a pickaxe that against rock. When a shield " +
            "on a friend breaks, the player who cast it gets the skill instead of the friend.",
            "shields hold as long as they say, and protecting others trains your Blood Magic.",
            "shields hold longer against axes and pickaxes. A caster without this mod gets no skill for shields on " +
            "players who have it."));
        KeepHighGround = c.Bind(Category, "Keep High And Deep Ground", false, SettingText.ServerChange(
            "Ground can be raised or dug farther than the game's 8 meters, and ground that was changed that far with " +
            "another mod keeps its shape. The game cuts it off at 8 meters each time it loads. Every player needs " +
            "this mod, or the ground differs between you. When another mod changes this limit, that mod decides.",
            "deep cellars, moats and high walls of earth, and worlds built that way look as they were made.",
            "players without this mod see other ground than you and can be stuck in it. When you switch it off " +
            "again, the ground goes back to 8 meters, so buildings on it can float or end up buried."));
        GroundMetres = c.Bind(
            Category, "Keep High And Deep Ground Up To Meters", UsualGroundMetres, SettingText.ServerNumber(
                "How many meters the ground may be raised or dug from where the world was made, while Keep High And " +
                "Deep Ground is on.",
                "you decide how far your players can go.",
                "a smaller number cuts off what was built beyond it.", new AcceptableValueRange<int>(8, 128)));
        CorrectFarMarks = c.Bind(
            Category, "Correct Objects Loaded From Too Far Away", false, SettingText.ServerChange(
                "WARNING: this changes your saved world, and switching it off again does not undo it. Make a copy of " +
                "the world first. Some saved objects are wrongly marked as visible from afar, so they load long " +
                "before you are near them. With this on the server or host looks through the whole world once when " +
                "it starts and takes that mark away. Nothing is deleted or moved, and objects of missing mods are " +
                "left alone. The log says how many were found.",
                "faster loading and less network traffic in worlds that have many of these objects.",
                "such objects no longer show in the distance and appear only when you come closer, also those that " +
                "another mod marked on purpose."));
        ModLog.Verbose($"GameplaySettings.BindThings: {c.Count} setting(s) bound so far");
    }

    private static void BindLooks(ConfigFile c)
    {
        LessSmokeAndDust = c.Bind(Category, "Less Smoke And Building Dust", false, SettingText.OwnChange(
            "Fires in the open make a third of the smoke, and building or breaking pieces makes a third of the dust. " +
            "Smoke under a roof or between walls stays the same and still hurts.",
            "more FPS near many fires and while you build.",
            "only what you see: thinner smoke makes a fire harder to spot from afar."));
        PlantsGiveNoLight = c.Bind(Category, "Glowing Plants Give No Light", false, SettingText.OwnChange(
            "Glowing plants, mushrooms and saplings still glow, but they no longer light up the ground around them.",
            "more FPS where many of them grow.",
            "it is darker around them, so at night and in caves they no longer help you to see."));
        FasterShips = c.Bind(Category, "Faster Ships", false, SettingText.ServerChange(
            "Sails pull one and a half times as strong. When the land ahead is not there yet, the ship goes on as in " +
            "the game until it is. This is a trial. Not proven yet.",
            "shorter journeys over the sea, for everybody on board.",
            "ships are faster than the game wants them to be, and new land comes in faster, which can cost frames."));
        FewerBees = c.Bind(Category, "Fewer Bees Around Beehives", false, SettingText.OwnChange(
            "Shows only a quarter of the bees around a beehive. The honey stays the same.",
            "more FPS near many beehives.",
            "only what you see: the hives look less busy."));
        ModLog.Verbose($"GameplaySettings.BindLooks: {c.Count} setting(s) bound so far");
    }
}
