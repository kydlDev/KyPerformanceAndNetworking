// ModSettings.cs - the player config entries and the dev-only Tunable values of the mod.

using BepInEx.Configuration;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Configuration;

/// <summary>
///     All settings in one place (user rule, every mod):
///     * PLAYER CONFIG (BepInEx entries below, bound once from Plugin.Awake): only what a player should change. Clear
///     descriptions, ranges, drop-downs (enums). Descriptions never mention older versions, old names or old values.
///     * DEV-ONLY values (Tunable fields below): fixed values chosen by the user, NOT in the player's file. The user's
///     KydlTools mod (F7) finds every static Tunable here by itself and lets the user change it in game - nothing to
///     register. When the user settles a value in game, it becomes the new fixed value / default here.
/// </summary>
internal static class ModSettings
{
    // --- dev-only fixed values (Tunables): not in the config file, KydlTools changes them for testing
    internal static readonly Tunable<float> ExampleSpeed = new("Example", "ExampleSpeed", 1f, 0f, 10f,
        "Example dev-only value (0-10, with a range as PROJECT_RULES 11 asks): replace or remove. Read it with " +
        "ModSettings.ExampleSpeed.Value.");

    /// <summary>
    ///     The category of everything that changes how the game plays (user, 2026-12-24). All of it is off by default.
    /// </summary>
    private const string GameplayChanges = "Gameplay changes";

    // [General]
    internal static ConfigEntry<bool> EnableMod { get; private set; }

    internal static ConfigEntry<bool> SmootherMultiplayer { get; private set; }

    internal static ConfigEntry<bool> SmootherAreaLoading { get; private set; }

    internal static ConfigEntry<bool> LighterBuildingChecks { get; private set; }

    internal static ConfigEntry<bool> LighterCreatureTargeting { get; private set; }

    internal static ConfigEntry<bool> LighterEquipmentAndAnimation { get; private set; }

    internal static ConfigEntry<bool> LighterMovement { get; private set; }

    internal static ConfigEntry<bool> LighterMining { get; private set; }

    internal static ConfigEntry<bool> SmootherMassActions { get; private set; }

    internal static ConfigEntry<bool> EvenMovement { get; private set; }

    internal static ConfigEntry<bool> FarBuildingsAsBlocks { get; private set; }

    internal static ConfigEntry<bool> NoSmallFarShadows { get; private set; }

    internal static ConfigEntry<bool> EqualThingsTogether { get; private set; }

    internal static ConfigEntry<bool> SkipTinyThings { get; private set; }

    internal static ConfigEntry<bool> FewerFarParticles { get; private set; }

    internal static ConfigEntry<bool> KeepsFrameRate { get; private set; }

    internal static ConfigEntry<int> KeepFrameRate { get; private set; }

    internal static ConfigEntry<bool> LighterMenus { get; private set; }

    internal static ConfigEntry<bool> LighterSmeltersAndChests { get; private set; }

    internal static ConfigEntry<bool> LighterLightsAndSounds { get; private set; }

    internal static ConfigEntry<bool> CalmerMemoryCleanup { get; private set; }

    internal static ConfigEntry<bool> GameBugFixes { get; private set; }

    // [Multiplayer]
    internal static ConfigEntry<int> UploadLimit { get; private set; }

    internal static ConfigEntry<bool> BestPlayerRunsCreatures { get; private set; }

    internal static ConfigEntry<bool> PreparePortals { get; private set; }

    // [Game start]
    internal static ConfigEntry<bool> SettingsFilesOnce { get; private set; }

    internal static ConfigEntry<bool> GoOnAfterModErrors { get; private set; }

    // [Memory]
    internal static ConfigEntry<bool> ReserveMemory { get; private set; }

    // [World saving]
    internal static ConfigEntry<bool> SaveOthersChanges { get; private set; }

    internal static ConfigEntry<bool> ShorterSaveFreeze { get; private set; }

    internal static ConfigEntry<bool> KeepMissingMods { get; private set; }

    internal static ConfigEntry<bool> SaveAtCalmMoment { get; private set; }

    // [Gameplay changes]
    internal static ConfigEntry<bool> QuickRoofProtection { get; private set; }

    internal static ConfigEntry<bool> SlowMotionInsteadOfFreezes { get; private set; }

    internal static ConfigEntry<bool> LovePotionAttracts { get; private set; }

    internal static ConfigEntry<bool> NoFishBeyondEdge { get; private set; }

    internal static ConfigEntry<bool> TamesForgetHome { get; private set; }

    internal static ConfigEntry<bool> HarvestIntoInventory { get; private set; }

    internal static ConfigEntry<bool> RaidsEndOnTime { get; private set; }

    internal static ConfigEntry<bool> MergeDroppedItems { get; private set; }

    internal static ConfigEntry<bool> CorrectFarMarks { get; private set; }

    internal static ConfigEntry<bool> LessSmokeAndDust { get; private set; }

    internal static ConfigEntry<bool> PlantsGiveNoLight { get; private set; }

    internal static ConfigEntry<bool> FewerBees { get; private set; }

    // no MenuKey: the mod's menu is a set of tabs in the KY hub (F6, KydlCore), see
    // src/Presentation/Hub/Registration/HubTabs.cs One functionality = one [General] switch "Enable <Category>"
    // (PROJECT_RULES 11), only when the mod has several of them, e.g.:
    //   public static ConfigEntry<bool> ColoursEnable; // bound in General as "Enable Colours" with the value of the
    //   old Colours Enable entry; on only when On && ColoursEnable.Value
    // [DebugLog]
    internal static ConfigEntry<bool> DebugLog { get; private set; }

    internal static ConfigEntry<bool> CheckResults { get; private set; }

    /// Is the mod switched on ([General] Enable Mod)? Off = inert: no effects; nothing built is removed.
    internal static bool On => EnableMod == null || EnableMod.Value;

    /// Plan file 13, OPT-01 to 03 and 05 to 08. Expected outcome: seven settings, all off.
    private static void BindOptionalChanges(ConfigFile c)
    {
        LovePotionAttracts = c.Bind(GameplayChanges, "Love Potion Attracts Creatures", false, DecidedByServer(
            "While a player's love potion works, the creature it is made for appears more often around him, as the " +
            "potion's own values say. Works for players who have this mod."));
        NoFishBeyondEdge = c.Bind(GameplayChanges, "No Fish Beyond The World Edge", false, DecidedByServer(
            "No new fish appear at the very edge of the world, where they would swim out of it and nobody can catch " +
            "them. Fish that are there already stay."));
        TamesForgetHome = c.Bind(GameplayChanges, "Tamed Animals Forget Their Old Home", false, DecidedByServer(
            "A tamed animal no longer gives up a fight because it is far from the place where it was found. Useful " +
            "when you take it along or keep it somewhere else."));
        HarvestIntoInventory = c.Bind(GameplayChanges, "Harvested Crops Go Into Inventory", false, DecidedByServer(
            "Crops you harvest go straight into your inventory. What does not fit or is too heavy falls to the " +
            "ground. When another player's PC takes care of the area, they fall to the ground as usual."));
        RaidsEndOnTime = c.Bind(GameplayChanges, "Raids End On Time", false, DecidedByServer(
            "A raid ends when its time is over, also when all players ran away. In the game it waits for them to " +
            "come back. Raid creatures appear only inside the area of the raid."));
        MergeDroppedItems = c.Bind(GameplayChanges, "Merge Dropped Items", false, DecidedByServer(
            "Equal items that lie within 4 meters of each other become one stack, so mining and raids leave fewer " +
            "objects behind. The game itself does that only with more than 200 items around."));
        CorrectFarMarks = c.Bind(GameplayChanges, "Correct Objects Loaded From Too Far Away", false, DecidedByServer(
            "WARNING: this changes your saved world, and switching it off again does not undo it. Make a copy of the " +
            "world first. Some saved objects are wrongly marked as visible from afar, so they load long before you " +
            "are near them. With this on the server or host looks through the whole world once when it starts and " +
            "takes that mark away. What it can mean: such objects no longer show in the distance and appear only " +
            "when you come closer, also those that another mod marked on purpose. Nothing is deleted or moved, and " +
            "objects of missing mods are left alone. The log says how many were found."));
        LessSmokeAndDust = c.Bind(GameplayChanges, "Less Smoke And Building Dust", false,
            "Fires in the open make a third of the smoke, and building or breaking pieces makes a third of the dust. " +
            "Smoke under a roof or between walls stays the same and still hurts. Only changes what you see.");
        PlantsGiveNoLight = c.Bind(GameplayChanges, "Glowing Plants Give No Light", false,
            "Glowing plants, mushrooms and saplings still glow, but they no longer light up the ground around them. " +
            "More FPS where many of them grow. Only changes what you see.");
        FewerBees = c.Bind(GameplayChanges, "Fewer Bees Around Beehives", false,
            "Shows only a quarter of the bees around a beehive. The honey stays the same. Only changes what you see.");
        ModLog.Verbose($"ModSettings.BindOptionalChanges: [{GameplayChanges}] is complete");
    }

    /// A setting of the server: an admin or the host switches it, the server keeps it and uses it for everybody.
    private static ConfigDescription DecidedByServer(string text)
    {
        var description = new ConfigDescription(text + " Only an admin or the host can switch this: the server then " +
            "uses it for everybody. Does nothing on a server without this " +
            "mod.", null, new ConfigurationManagerAttributes { IsAdminOnly = true });
        ModLog.Verbose($"ModSettings.DecidedByServer: returns a description with {description.Tags.Length} tag(s)");
        return description;
    }

    /// The gate of one feature (IFeature.IsEnabled): Enable Mod AND its own [General] Enable {Feature} (null = a mod
    /// with one feature: Enable Mod only). Read at call time, never cached, so a config change applies at once.
    internal static bool FeatureOn(ConfigEntry<bool> ownEnable)
    {
        bool on = On && (ownEnable == null || ownEnable.Value);
        if (RuleLog.IsOn() && ModLog.IsDue("ModSettings.FeatureOn", RuleLog.DetailSeconds))
        {
            ModLog.Every("ModSettings.FeatureOn", RuleLog.DetailSeconds,
                $"ModSettings.FeatureOn: returns {on} - enableMod={On}, " +
                $"own={(ownEnable == null ? "<none>" : ownEnable.Value.ToString())}");
        }

        return on;
    }

    /// Expected outcome: every player entry is bound (returns that check).
    internal static bool Bind(ConfigFile c)
    {
        string[]
            savedLines =
                ConfigTools.Capture(c); // before the first Bind: every Bind saves the file with what BepInEx parsed

        // a setting that moves or gets another name later keeps the player's value: the default of the new entry is
        // then KyMovedSettings.Old(c, true, "Old section", "Old key")
        EnableMod = c.Bind("General", "Enable Mod", true,
            ConfigOrder.First(
                "Switches the whole mod on / off while playing. Off: no effects from this mod; things already built " +
                "stay in the world."));
        SmootherMultiplayer = c.Bind("General", "Enable Smoother Multiplayer", true,
            "Less lag with several players: everybody gets updates at a steady pace, the most important ones first, " +
            "and fast connections are used fully. Helps most on the server or host. A client with this on sends its " +
            "own updates better. Players without the mod can join.");
        SmootherAreaLoading = c.Bind("General", "Enable Smoother Area Loading", true,
            "Fewer freezes when you travel, use a portal or walk into a big base: the land nearest to you appears " +
            "first, objects appear as fast as your PC can handle, and what you leave behind is removed bit by bit.");
        LighterBuildingChecks = c.Bind("General", "Enable Lighter Building Checks", true,
            "More FPS in and around big bases: the game keeps checking every building piece for support, rain and " +
            "damage. Pieces where nothing changed are skipped, and the rest is spread evenly. Building rules, damage " +
            "and collapsing stay the same.");
        LighterCreatureTargeting = c.Bind("General", "Enable Lighter Creature Targeting", true,
            "More FPS near many creatures: a creature looks at its nearest enemies first and stops at the first one " +
            "it notices. It attacks the same target as without the mod.");
        LighterEquipmentAndAnimation = c.Bind("General", "Enable Lighter Equipment And Animation", true,
            "More FPS with many players, creatures or armor stands in view: their gear, hair and animations are only " +
            "updated when something changed. They look the same.");
        LighterMovement = c.Bind("General", "Enable Lighter Movement And Water", true,
            "Less work for things that stand still: items and creatures of other players that do not move, trees and " +
            "rocks on unchanged ground, creatures on ground that cannot hurt them, and waves between two physics " +
            "steps. Everything moves as before.");
        LighterMining = c.Bind("General", "Enable Lighter Mining", true,
            "No freeze when a large ore deposit falls apart: its parts break over several frames, and its shape is " +
            "built once instead of once per part. The same parts break and give the same ore.");
        SmootherMassActions = c.Bind("General", "Enable Smoother Mass Actions", true,
            "No freeze when very much is hit, harvested, removed or repaired in the same moment, for example with " +
            "mods that break a whole ore deposit, a field or a wood in one swing. The first of it happens at once, " +
            "the rest over the next frames, with the same result and the same drops. Works with every mod. Such a " +
            "moment shows fewer hit effects and sounds than there are hits. Fights are never delayed.");
        LighterMenus = c.Bind("General", "Enable Lighter Menus And Build Mode", true,
            "The build window, crafting window, item texts, status icons and the text under the crosshair are filled " +
            "again when something in them changes, and ten times a second, instead of in every frame. Snapping looks " +
            "at every near building piece once. Everything shows the same.");
        LighterSmeltersAndChests = c.Bind("General", "Enable Lighter Smelters And Chests", true,
            "Less stutter when you come back to a base with many smelters, and while a ship or cart with cargo " +
            "moves. Empty stations are no longer sent to every player each second. Smelters do not work faster: they " +
            "produce exactly as much as without the mod.");
        LighterLightsAndSounds = c.Bind("General", "Enable Lighter Lights And Sounds", true,
            "More FPS in bases with many fires and torches: what you cannot hear or see from where you stand is not " +
            "calculated. It sounds and looks the same.");
        CalmerMemoryCleanup = c.Bind("General", "Enable Calmer Memory Cleanup", true,
            "Fewer short freezes: the game's hourly cleanup waits for a loading screen, the menu or an empty server, " +
            "and memory is tidied up behind the loading screen instead of in play or in a fight. What a world you " +
            "left still used is given back.");
        GameBugFixes = c.Bind("General", "Enable Game Bug Fixes", true,
            "Repairs small bugs of the game: things in cellars that are lifted through the floor, staying wet until " +
            "you log out, creatures that cannot die, crops that stop growing, areas that are filled twice after an " +
            "error, fires without sound, serpents that hang at low FPS, nights that take too long to sleep through " +
            "on a slow server, feasts that show the wrong number of portions, and a few more.");
        UploadLimit = c.Bind("Multiplayer", "Upload Limit In KB Per Second", 1024, new ConfigDescription(
            "The most this PC uploads to all other players together, in kilobytes per second (128-20480). Only " +
            "important when you host: set it a little below your real upload speed. 1024 KB per second is about 8 " +
            "Mbit per second. Needs Enable Smoother Multiplayer.", new AcceptableValueRange<int>(128, 20480)));
        BestPlayerRunsCreatures = c.Bind("Multiplayer", "Best Player Runs Each Creature", false,
            "In the game the first player who comes near a creature calculates it for everybody, whatever his " +
            "connection or his PC is like. With this on the server gives it to the player with whom all others near " +
            "it see it best, never in the middle of a blow. For servers with two or more players; the server and " +
            "best all players need the mod. New and not tried in large fights yet.");
        FarBuildingsAsBlocks = c.Bind("Drawing", "Draw Far Buildings As Blocks", false,
            "Walls, floors, beams and roofs farther than about 30 m are drawn as blocks of 16 m instead of one by " +
            "one. Much less work for the processor in large bases; uses up to 256 MB of the graphics card. Doors, " +
            "fires, chests and everything near you are drawn by the game. New: compare how it looks with it on and " +
            "off.");
        NoSmallFarShadows = c.Bind("Drawing", "No Shadows Of Small Far Things", false,
            "Dropped items, crops, berries and other things under two metres cast no shadow from 60 m on. Buildings, " +
            "trees, creatures and players keep theirs. More FPS near fields and camps; compare how it looks.");
        EqualThingsTogether = c.Bind("Drawing", "Draw Equal Trees And Rocks Together", false,
            "Trees, rocks and bushes of the same kind are drawn in one go instead of one by one, where the game does " +
            "not do that yet. Less work for the processor in woods. Everything should look the same: compare it with " +
            "this on and off.");
        SkipTinyThings = c.Bind("Drawing", "Skip Things Too Small To See", false,
            "Far things that would be only a point or two on your screen are not drawn, also each single stone of a " +
            "ruin. Helps most with a large view distance and where very much lies around, such as the Ashlands and " +
            "the Deep North. Creatures and players are always drawn.");
        FewerFarParticles = c.Bind("Drawing", "Fewer Particles Far Away", false,
            "Embers, smoke, sparks and drifting snow of far objects rest while they are only a small spot on your " +
            "screen, and go on when you come closer. More FPS with a large view distance, above all in the Ashlands " +
            "and the Deep North. Weather and everything near you stay the same.");
        KeepsFrameRate = c.Bind("Drawing", "Keep A Steady Frame Rate", false,
            "While the frame rate stays below the one you want, a little of the far picture is taken away, one step " +
            "at a time: shadows, lights, grass, details. It comes back when there is time again. Nothing near you " +
            "changes, and your graphics settings are not touched.");
        KeepFrameRate = c.Bind("Drawing", "Frame Rate To Keep", 60, new ConfigDescription(
            "The frames per second that Keep A Steady Frame Rate tries to hold (30-240).",
            new AcceptableValueRange<int>(30, 240)));
        EvenMovement = c.Bind("Multiplayer", "Even Movement Of Other Players", false,
            "Other players and the creatures they run move evenly in every frame, instead of being pulled towards a " +
            "guessed place. They are drawn about a tenth of a second late, 0.2 seconds at most when they are near. " +
            "Best when they have this mod too. It changes what you see, so try it and compare.");
        PreparePortals = c.Bind("Multiplayer", "Prepare The Other Side Of Portals", false,
            "While you stand at a connected portal, your PC prepares the ground of the other side, and a server with " +
            "this on sends its objects as long as nothing around you is waiting. The loading screen gets shorter; it " +
            "uses a little more memory and traffic.");
        SettingsFilesOnce = c.Bind("Game start", "Write Settings Files Once", false,
            "While the game starts, most mods write their whole settings file again for every single setting. With " +
            "this on each file is written once when the main menu appears, and only if something in it is new. Works " +
            "for mods that start after this one. For large mod packs; takes effect at the next start.");
        GoOnAfterModErrors = c.Bind("Game start", "Keep Loading When A Mod Fails", false,
            "When another mod has an error while the world starts, while objects appear or in the camera, everything " +
            "after it is left out and the world can stay empty. With this on only the broken step is left out, and " +
            "the log names the mod. The broken mod itself may still not work. Saving and loading are never touched.");
        ReserveMemory = c.Bind("Memory", "Reserve Memory For Fewer Cleanups", false,
            "The game cleans up its memory less often when it has more of it. This keeps 256 MB in reserve on a PC " +
            "with 16 GB and 512 MB on a PC with 32 GB or more; with less than 16 GB it does nothing. Try it if you " +
            "notice short, regular stutters.");
        SaveOthersChanges = c.Bind("World saving", "Always Save Changes Of Other Players", true,
            "Prevents lost items: the game can leave out what another player changed, for example what he put into a " +
            "chest, when it saves the world. With this on it is always saved. Only does something on the server or " +
            "host. It does not change how long a save takes.");
        ShorterSaveFreeze = c.Bind("World saving", "Shorter Freeze During World Save", false,
            "Shortens the short freeze when the world is saved: only the areas that changed are copied, not the " +
            "whole world. Only does something on the server or host. Experimental, so it is off: keep a backup of " +
            "your world when you try it.");
        SaveAtCalmMoment = c.Bind("World saving", "Save At A Calm Moment", true,
            "For the player who hosts: the automatic save waits until you stand still, sit, or have a menu or the " +
            "map open, three minutes at most and never in a fight. The map in your character file is packed quicker " +
            "for everybody, with the same content.");
        KeepMissingMods = c.Bind("World saving", "Keep Objects Of Missing Mods", true,
            "When a mod is missing or failed to start, the game deletes everything that was built with it as soon as " +
            "somebody comes near. With this on it stays in the world, unseen, until the mod is back. Switch it off " +
            "to clean up after a mod you removed for good. Only does something on the server or host.");
        QuickRoofProtection = c.Bind(GameplayChanges, "Roofs Protect Within Seconds", false, DecidedByServer(
            "A new roof protects the pieces below it from rain within seconds, and a removed roof stops protecting " +
            "them just as fast. Without this it can take the game several minutes to notice. Needs Enable Lighter " +
            "Building Checks."));
        SlowMotionInsteadOfFreezes = c.Bind(GameplayChanges, "Slow Motion Instead Of Freezes", false,
            "For slow PCs that join other players: when the game stays below 20 FPS for a moment, movement and " +
            "physics on your PC run in slight slow motion until it has recovered, instead of making the stutter " +
            "worse. Does nothing on the server, for a host, or in single player.");
        BindOptionalChanges(c);
        DebugLog = c.Bind("DebugLog", "Enable", false,
            "Writes detailed lines about everything the mod does to the BepInEx log (for bug reports). Leave off " +
            "while playing normally.");

        CheckResults = c.Bind("DebugLog", "Compare Results With The Game", false,
            "For testing: several parts of the mod calculate a result and let the game calculate it too. A part that " +
            "gets another result than the game switches itself off and writes a warning. Costs FPS, so leave it off " +
            "while playing normally.");

        ConfigTools.ApplyCommaFix(c, savedLines); // after every Bind: "3,5" typed by hand means 3.5, not 35
        ConfigTools.DropRemoved(c);

        EnableMod.SettingChanged += (s, e) => ModLog.Info("Config: Enable Mod = " + EnableMod.Value +
                                                          (EnableMod.Value
                                                              ? ", the mod is on"
                                                              : ", the mod is inert (no effects)"));
        ModLog.Verbose("Config: bound (Enable Mod " + EnableMod.Value + ", debug log " + DebugLog.Value + ")");
        return EnableMod != null && DebugLog != null;
    }
}
