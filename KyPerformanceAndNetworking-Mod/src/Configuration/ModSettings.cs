// ModSettings.cs - the player config entries and the dev-only Tunable values of the mod.

using BepInEx.Configuration;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Configuration;

/// <summary>
///     All settings in one place (user rule, every mod):
///     * PLAYER CONFIG (BepInEx entries below, bound once from Plugin.Awake): only what a player should change. Clear
///     descriptions, ranges, drop-downs (enums). Descriptions never mention older versions, old names or old values.
///     * DEV-ONLY values: a static Tunable field here (KydlTools finds it by itself); this mod has none now.
/// </summary>
internal static class ModSettings
{
    /// <summary>
    ///     The category of everything that changes how the game plays (user, 2026-12-24). All of it is off by default,
    ///     and nothing of it works before the player or admin ticked the first setting of it (D-020).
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

    internal static ConfigEntry<bool> EvenMist { get; private set; }

    internal static ConfigEntry<bool> FastLane { get; private set; }

    internal static ConfigEntry<bool> NoFarSignText { get; private set; }

    internal static ConfigEntry<bool> FarPlantsGiveNoLight { get; private set; }

    internal static ConfigEntry<int> PlantGlowPercent { get; private set; }

    internal static ConfigEntry<bool> CalmFarFigures { get; private set; }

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
    internal static ConfigEntry<bool> GameplayUnderstood { get; private set; }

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

    internal static ConfigEntry<bool> FairShields { get; private set; }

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

    /// The gate of one feature (IFeature.IsEnabled): Enable Mod AND its own [General] Enable {Feature} (null = a mod
    /// with one feature: Enable Mod only). In [Gameplay changes] also the checkbox above the category. Read at call
    /// time, never cached, so a config change applies at once.
    internal static bool FeatureOn(ConfigEntry<bool> ownEnable)
    {
        bool on = On && (ownEnable == null || (ownEnable.Value &&
                                               (ownEnable.Definition.Section != GameplayChanges ||
                                                GameplayConsent.Allows(ownEnable))));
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
        BindGeneral(c);
        BindMultiplayer(c);
        BindDrawing(c);
        BindStart(c);
        BindSaving(c);
        BindGameplay(c);
        BindDebug(c);
        GameplayConsent.Use(GameplayUnderstood, c);

        ConfigTools.ApplyCommaFix(c, savedLines); // after every Bind: "3,5" typed by hand means 3.5, not 35
        ConfigTools.DropRemoved(c);

        EnableMod.SettingChanged += (s, e) => ModLog.Info("Config: Enable Mod = " + EnableMod.Value +
                                                          (EnableMod.Value
                                                              ? ", the mod is on"
                                                              : ", the mod is inert (no effects)"));
        ModLog.Verbose("Config: bound (Enable Mod " + EnableMod.Value + ", debug log " + DebugLog.Value + ")");
        return EnableMod != null && DebugLog != null;
    }

    /// One switch for every category.
    private static void BindGeneral(ConfigFile c)
    {
        EnableMod = c.Bind("General", "Enable Mod", true, ConfigOrder.First(SettingText.Of(
            "Switches the whole mod on / off while playing. Off: no effects from this mod; things already built stay " +
            "in the world.",
            "with one click you can compare how the game runs with and without the mod.")));
        SmootherMultiplayer = c.Bind("General", "Enable Smoother Multiplayer", true, SettingText.Of(
            "Everybody gets updates at a steady pace, the most important ones first, and fast connections are used " +
            "fully. Helps most on the server or host; a client with this on sends its own updates better. Players " +
            "without the mod can join.",
            "less lag with several players, fewer hits and items that get lost on the way, and no freeze on the " +
            "server when somebody leaves."));
        SmootherAreaLoading = c.Bind("General", "Enable Smoother Area Loading", true, SettingText.Of(
            "The land nearest to you appears first, objects appear as fast as your PC can handle, and what you leave " +
            "behind is removed bit by bit.",
            "fewer freezes when you travel, use a portal or walk into a big base, and shorter loading screens."));
        LighterBuildingChecks = c.Bind("General", "Enable Lighter Building Checks", true, SettingText.Of(
            "The game keeps checking every building piece for support, rain and damage. Pieces where nothing changed " +
            "are skipped, and the rest is spread evenly. Building rules, damage and collapsing stay the same.",
            "more FPS in and around big bases."));
        LighterCreatureTargeting = c.Bind("General", "Enable Lighter Creature Targeting", true, SettingText.Of(
            "A creature looks at its nearest enemies first and stops at the first one it notices, and large groups " +
            "look for their way one after the other. It attacks the same target as without the mod.",
            "more FPS near many creatures, and less stutter when a raid or a herd appears."));
        LighterEquipmentAndAnimation = c.Bind("General", "Enable Lighter Equipment And Animation", true, SettingText.Of(
            "Gear, hair and animations of players, creatures and armor stands are only updated when something " +
            "changed. They look the same.",
            "more FPS with many of them in view."));
        LighterMovement = c.Bind("General", "Enable Lighter Movement And Water", true, SettingText.Of(
            "Leaves out work for things that stand still: items and creatures of other players that do not move, " +
            "trees and rocks on unchanged ground, creatures on ground that cannot hurt them, and waves between two " +
            "physics steps. Creatures of other players are reported to the physics engine all at once. Everything " +
            "moves as before.",
            "more FPS in woods, on the water and wherever a lot lies around."));
        LighterMining = c.Bind("General", "Enable Lighter Mining", true, SettingText.Of(
            "The parts of a large ore deposit break over several frames, and its shape is built once instead of once " +
            "per part. The same parts break and give the same ore.",
            "no freeze when a large ore deposit falls apart, and less work when deposits load."));
        SmootherMassActions = c.Bind("General", "Enable Smoother Mass Actions", true, SettingText.Of(
            "For moments in which very much is hit, harvested, removed or repaired at once, for example with mods " +
            "that break a whole ore deposit, a field or a wood in one swing. The first of it happens at once, the " +
            "rest over the next frames, with the same result and the same drops. Such a moment shows fewer hit " +
            "effects and sounds than there are hits. Fights are never delayed.",
            "no freeze in such a moment, for you and for the server, whichever mod or player causes it."));
        LighterMenus = c.Bind("General", "Enable Lighter Menus And Build Mode", true, SettingText.Of(
            "The build window, crafting window, item texts, status icons and the text under the crosshair are filled " +
            "again when something in them changes, and ten times a second, instead of in every frame. Snapping looks " +
            "at every near building piece once. Everything shows the same.",
            "more FPS while you build, craft or have a menu open."));
        LighterSmeltersAndChests = c.Bind("General", "Enable Lighter Smelters And Chests", true, SettingText.Of(
            "Smelters make up for the time you were away in one go, chests are read again only when something in " +
            "them changed, and empty stations are no longer sent to every player each second. Smelters do not work " +
            "faster: they produce exactly as much as without the mod.",
            "less stutter when you come back to a base with many smelters and while a ship or cart with cargo moves, " +
            "and less network traffic."));
        LighterLightsAndSounds = c.Bind("General", "Enable Lighter Lights And Sounds", true, SettingText.Of(
            "What you cannot hear or see from where you stand is not calculated. It sounds and looks the same.",
            "more FPS in bases with many fires and torches."));
        CalmerMemoryCleanup = c.Bind("General", "Enable Calmer Memory Cleanup", true, SettingText.Of(
            "The game's hourly cleanup waits for a loading screen, the menu or an empty server, and memory is tidied " +
            "up behind the loading screen instead of in play or in a fight. What a world you left still used is " +
            "given back.",
            "fewer short freezes, and memory that grows less in long sessions."));
        GameBugFixes = c.Bind("General", "Enable Game Bug Fixes", true, SettingText.Of(
            "Repairs small bugs of the game: things in cellars that are lifted through the floor, staying wet until " +
            "you log out, creatures that cannot die, crops that stop growing, areas that are filled twice after an " +
            "error, fires without sound, serpents that hang at low FPS, nights that take too long to sleep through " +
            "on a slow server, feasts that show the wrong number of portions, and a few more.",
            "the game does what it was made to do in these cases."));
        ModLog.Verbose($"ModSettings.BindGeneral: {c.Count} setting(s) bound so far");
    }

    /// Expected outcome: all of [Multiplayer] is bound.
    private static void BindMultiplayer(ConfigFile c)
    {
        UploadLimit = c.Bind("Multiplayer", "Upload Limit In KB Per Second", 1024, new ConfigDescription(SettingText.Of(
                "The most this PC uploads to all other players together, in kilobytes per second (128-20480). Only " +
                "important when you host: set it a little below your real upload speed. 1024 KB per second is about " +
                "8 Mbit per second. Needs Enable Smoother Multiplayer.",
                "a value that fits your line keeps it from filling up, which would delay everything for everybody."),
            new AcceptableValueRange<int>(128, 20480)));
        BestPlayerRunsCreatures = c.Bind("Multiplayer", "Best Player Runs Each Creature", false, SettingText.Of(
            "In the game the first player who comes near a creature calculates it for everybody, whatever his " +
            "connection or his PC is like. With this on the server gives it to the player with whom all others near " +
            "it see it best, never in the middle of a blow. For servers with two or more players; the server and " +
            "best all players need the mod. New and not tried in large fights yet.",
            "creatures lag less for the group when one player has a slow PC or a bad connection."));
        EvenMovement = c.Bind("Multiplayer", "Even Movement Of Other Players", false, SettingText.Of(
            "Other players and the creatures they run move evenly in every frame, instead of being pulled towards a " +
            "guessed place. They are drawn about a tenth of a second late, 0.2 seconds at most when they are near. " +
            "Works best when they have this mod too. It changes what you see, so try it and compare.",
            "other players, ships and creatures no longer jerk or slide back."));
        FastLane = c.Bind("Multiplayer", "Fast Lane For Movement", false, SettingText.Of(
            "Where players and creatures are is also sent in small messages that never wait for a lost one. Works " +
            "between a server and players who all have this mod and this setting on, and not with crossplay. It " +
            "rests while \"Even Movement Of Other Players\" is on.",
            "other players and creatures no longer stop and jump on a bad connection."));
        PreparePortals = c.Bind("Multiplayer", "Prepare The Other Side Of Portals", false, SettingText.Of(
            "While you stand at a connected portal, your PC prepares the ground of the other side, and a server with " +
            "this on sends its objects as long as nothing around you is waiting. Uses a little more memory and " +
            "traffic.",
            "shorter loading screens at portals."));
        ModLog.Verbose($"ModSettings.BindMultiplayer: {c.Count} setting(s) bound so far");
    }

    /// Expected outcome: all of [Drawing] is bound.
    private static void BindDrawing(ConfigFile c)
    {
        FarBuildingsAsBlocks = c.Bind("Drawing", "Draw Far Buildings As Blocks", true, SettingText.Of(
            "Walls, floors, beams and roofs farther than about 30 m are drawn as blocks of 16 m instead of one by " +
            "one. Uses up to 256 MB of the graphics card. Doors, fires, chests and everything near you are drawn by " +
            "the game. New: compare how it looks with it on and off.",
            "more FPS in large bases, because the processor has much less to draw."));
        NoSmallFarShadows = c.Bind("Drawing", "No Shadows Of Small Far Things", true, SettingText.Of(
            "Dropped items, crops, berries and other things under two metres cast no shadow from 60 m on. Buildings, " +
            "trees, creatures and players keep theirs. Compare how it looks.",
            "more FPS near fields and camps."));
        EqualThingsTogether = c.Bind("Drawing", "Draw Equal Trees And Rocks Together", true, SettingText.Of(
            "Trees, rocks and bushes of the same kind are drawn in one go instead of one by one, where the game does " +
            "not do that yet. Everything should look the same: compare it with this on and off.",
            "more FPS in woods, because the processor has less to draw."));
        SkipTinyThings = c.Bind("Drawing", "Skip Things Too Small To See", true, SettingText.Of(
            "Far things that would be only a point or two on your screen are not drawn, also each single stone of a " +
            "ruin. Creatures and players are always drawn.",
            "more FPS with a large view distance and where very much lies around, such as the Ashlands and the Deep " +
            "North."));
        EvenMist = c.Bind("Drawing", "Even Mist At Any Frame Rate", true, SettingText.Of(
            "The mist of the Mistlands is made by time. In the game a PC with more FPS makes more of it, so there it " +
            "gets a little thinner with this.",
            "more FPS in the mist on fast PCs, and the mist looks the same for everybody."));
        CalmFarFigures = c.Bind("Drawing", "Animate Far Creatures Less Often", true, SettingText.Of(
            "In a crowd, creatures and players more than 20 meters away are animated 10 to 20 times a second instead " +
            "of in every step. They walk just as fast. The nearest ones, bosses and everyone who fights stay as they " +
            "are.",
            "a little more FPS near large herds of tame animals on weaker PCs. On a powerful PC you will hardly " +
            "notice it. It might also help on servers with 10 or more players in one place."));
        NoFarSignText = c.Bind("Drawing", "No Text On Far Signs", true, SettingText.Of(
            "The text of signs more than 45 meters away is not drawn. It comes back when you get closer than 40 " +
                "meters.",
            "more FPS in bases with many signs."));
        FarPlantsGiveNoLight = c.Bind("Drawing", "Dim Glowing Plants", true, SettingText.Of(
            "Thistles, yellow mushrooms and other glowing plants glow much less, near and far. Their light on the " +
            "ground fades from 6 meters on and is off from 10 meters on.",
            "much more FPS in farms and gardens with hundreds of glowing plants, and no blinding fields."));
        PlantGlowPercent = c.Bind("Drawing", "Glow Of Plants In Percent", 10, new ConfigDescription(SettingText.Of(
                "How much of their glow the plants keep with Dim Glowing Plants (0-100). 100 is the glow of the game.",
                "you choose how your garden looks."),
            new AcceptableValueRange<int>(0, 100)));
        FewerFarParticles = c.Bind("Drawing", "Fewer Particles Far Away", true, SettingText.Of(
            "Embers, smoke, sparks and drifting snow of far objects rest while they are only a small spot on your " +
            "screen, and go on when you come closer. Weather and everything near you stay the same.",
            "more FPS with a large view distance, above all in the Ashlands and the Deep North."));
        KeepsFrameRate = c.Bind("Drawing", "Keep A Steady Frame Rate", true, SettingText.Of(
            "While the frame rate stays below the one you want, a little of the far picture is taken away, one step " +
            "at a time: shadows, lights, grass, details. It comes back when there is time again. Nothing near you " +
            "changes, and your graphics settings are not touched.",
            "a steadier frame rate in heavy places without changing your settings each time."));
        KeepFrameRate = c.Bind("Drawing", "Frame Rate To Keep", 60, new ConfigDescription(SettingText.Of(
                "The frames per second that Keep A Steady Frame Rate tries to hold (30-240).",
                "you choose what matters more to you: a higher number for more FPS, a lower one for a fuller far " +
                "picture."),
            new AcceptableValueRange<int>(30, 240)));
        ModLog.Verbose($"ModSettings.BindDrawing: {c.Count} setting(s) bound so far");
    }

    /// Expected outcome: all of [Game start] and [Memory] is bound.
    private static void BindStart(ConfigFile c)
    {
        SettingsFilesOnce = c.Bind("Game start", "Write Settings Files Once", false, SettingText.Of(
            "While the game starts, most mods write their whole settings file again for every single setting. With " +
            "this on each file is written once when the main menu appears, and only if something in it is new. Works " +
            "for mods that start after this one. Takes effect at the next start.",
            "a faster game start with large mod packs, and less writing on your disk."));
        GoOnAfterModErrors = c.Bind("Game start", "Keep Loading When A Mod Fails", false, SettingText.Of(
            "When another mod has an error while the world starts, while objects appear or in the camera, everything " +
            "after it is left out and the world can stay empty. With this on only the broken step is left out, and " +
            "the log names the mod. The broken mod itself may still not work. Saving and loading are never touched.",
            "you can still play when one mod is broken, and you learn which one it is."));
        ReserveMemory = c.Bind("Memory", "Reserve Memory For Fewer Cleanups", false, SettingText.Of(
            "The game cleans up its memory less often when it has more of it. This keeps 256 MB in reserve on a PC " +
            "with 16 GB and 512 MB on a PC with 32 GB or more; with less than 16 GB it does nothing.",
            "fewer of the short, regular stutters."));
        ModLog.Verbose($"ModSettings.BindStart: {c.Count} setting(s) bound so far");
    }

    /// Expected outcome: all of [World saving] is bound.
    private static void BindSaving(ConfigFile c)
    {
        SaveOthersChanges = c.Bind("World saving", "Always Save Changes Of Other Players", true, SettingText.Of(
            "The game can leave out what another player changed, for example what he put into a chest, when it saves " +
            "the world. With this on it is always saved. Only does something on the server or host. It does not " +
            "change how long a save takes.",
            "no items or changes that are gone after the server was started again."));
        ShorterSaveFreeze = c.Bind("World saving", "Shorter Freeze During World Save", false, SettingText.Of(
            "When the world is saved, only the areas that changed are copied, not the whole world. Only does " +
            "something on the server or host. Experimental, so it is off: keep a backup of your world when you try it.",
            "a shorter freeze at every save, above all in large worlds."));
        SaveAtCalmMoment = c.Bind("World saving", "Save At A Calm Moment", true, SettingText.Of(
            "For the player who hosts: the automatic save waits until you stand still, sit, or have a menu or the " +
            "map open, three minutes at most and never in a fight. The map in your character file is packed quicker " +
            "for everybody, with the same content.",
            "the freeze of a save comes when it does not disturb you."));
        KeepMissingMods = c.Bind("World saving", "Keep Objects Of Missing Mods", true, SettingText.Of(
            "When a mod is missing or failed to start, the game deletes everything that was built with it as soon as " +
            "somebody comes near. With this on it stays in the world, unseen, until the mod is back. Switch it off " +
            "to clean up after a mod you removed for good. Only does something on the server or host.",
            "a broken update or a forgotten mod no longer destroys what you built."));
        ModLog.Verbose($"ModSettings.BindSaving: {c.Count} setting(s) bound so far");
    }

    /// The checkbox first: everything after it waits for it (D-020).
    private static void BindGameplay(ConfigFile c)
    {
        GameplayUnderstood = c.Bind(GameplayChanges, SettingText.Understood, false, ConfigOrder.First(SettingText.Of(
            "The switch for this whole category: while it is off, nothing in it works, whatever is switched on " +
            "below. These settings change how the game plays or looks, so read the benefits and the side effects of " +
            "a setting before you use it. On a server an admin's checkbox counts for what the server decides, and " +
            "your own for changes on your PC.",
            "nobody gets a changed game by mistake.")));
        QuickRoofProtection = c.Bind(GameplayChanges, "Roofs Protect Within Seconds", false, SettingText.ServerChange(
            "A new roof protects the pieces below it from rain within seconds, and a removed roof stops protecting " +
            "them just as fast. In the game it can take several minutes until that is noticed. Needs Enable Lighter " +
            "Building Checks.",
            "a new house stops rotting at once, and you see right away whether a roof covers what it should.",
            "when a roof breaks or is taken away, rain begins to damage the pieces below it sooner than in the game."));
        SlowMotionInsteadOfFreezes = c.Bind(GameplayChanges, "Slow Motion Instead Of " +
                                                             "Freezes", false, SettingText.OwnChange(
            "For slow PCs that join other players: when the game stays below 20 FPS for a moment, movement and " +
            "physics on your PC run in slight slow motion until it has recovered. Does nothing on the server, for a " +
            "host, or in single player.",
            "a stutter ends sooner instead of getting worse and worse.",
            "for these seconds you, and the creatures your PC runs, move slower than everybody else, so in a fight " +
            "you hit and dodge later."));
        LovePotionAttracts = c.Bind(GameplayChanges, "Love Potion Attracts Creatures", false, SettingText.ServerChange(
            "While a player's love potion works, the creature it is made for appears more often around him, as the " +
            "potion's own values say. Works for players who have this mod.",
            "the potion does what its values promise.",
            "more of these creatures than in the game, which can be dangerous near a base, and more of what they " +
            "drop."));
        NoFishBeyondEdge = c.Bind(GameplayChanges, "No Fish Beyond The World Edge", false, SettingText.ServerChange(
            "No new fish appear at the very edge of the world, where they would swim out of it. Fish that are there " +
            "already stay.",
            "no fish that nobody can catch, and fewer objects in the world.",
            "the outermost water of the world has no new fish."));
        TamesForgetHome = c.Bind(GameplayChanges, "Tamed Animals Forget Their Old " +
                                                  "Home", false, SettingText.ServerChange(
            "A tamed animal no longer gives up a fight because it is far from the place where it was found.",
            "animals you take along or keep somewhere else fight at your side to the end.",
            "they no longer break off a fight for that reason, so they can follow an enemy farther and die more " +
            "easily."));
        HarvestIntoInventory = c.Bind(GameplayChanges, "Harvested Crops Go Into " +
                                                       "Inventory", false, SettingText.ServerChange(
            "Crops you harvest go straight into your inventory. What does not fit or is too heavy falls to the " +
            "ground. When another player's PC takes care of the area, they fall to the ground as usual.",
            "no picking up after a harvest, and far fewer objects on the ground in large fields.",
            "harvesting is quicker than in the game, your inventory fills up by itself, and nobody else can pick up " +
            "what you harvested."));
        RaidsEndOnTime = c.Bind(GameplayChanges, "Raids End On Time", false, SettingText.ServerChange(
            "A raid ends when its time is over, also when all players ran away. In the game it waits for them to " +
            "come back. Raid creatures appear only inside the area of the raid.",
            "no raid that waits for you for hours, and none that spreads over the land around it.",
            "raids get easier: you can run away until the time is over, and then you miss what its creatures would " +
            "have dropped."));
        MergeDroppedItems = c.Bind(GameplayChanges, "Merge Dropped Items", false, SettingText.ServerChange(
            "Equal items that lie within 4 meters of each other become one stack. The game itself does that only " +
            "with more than 200 items around.",
            "fewer objects after mining, woodcutting and raids, so more FPS and less network traffic, and less to " +
            "pick up.",
            "items you laid out next to each other, for decoration or to sort them, become one stack too, and an " +
            "item can jump up to 4 meters."));
        FairShields = c.Bind(GameplayChanges, "Fair Magic Shields", false, SettingText.ServerChange(
            "Magic shields, such as that of the Staff of Protection, lose only what would hurt you. In the game an " +
            "axe also takes its strength against wood off the shield, and a pickaxe that against rock. When a shield " +
            "on a friend breaks, the player who cast it gets the skill instead of the friend.",
            "shields hold as long as they say, and protecting others trains your Blood Magic.",
            "shields hold longer against axes and pickaxes. A caster without this mod gets no skill for shields on " +
            "players who have it."));
        CorrectFarMarks = c.Bind(GameplayChanges, "Correct Objects Loaded From Too Far " +
                                                  "Away", false, SettingText.ServerChange(
            "WARNING: this changes your saved world, and switching it off again does not undo it. Make a copy of the " +
            "world first. Some saved objects are wrongly marked as visible from afar, so they load long before you " +
            "are near them. With this on the server or host looks through the whole world once when it starts and " +
            "takes that mark away. Nothing is deleted or moved, and objects of missing mods are left alone. The log " +
            "says how many were found.",
            "faster loading and less network traffic in worlds that have many of these objects.",
            "such objects no longer show in the distance and appear only when you come closer, also those that " +
            "another mod marked on purpose."));
        LessSmokeAndDust = c.Bind(GameplayChanges, "Less Smoke And Building Dust", false, SettingText.OwnChange(
            "Fires in the open make a third of the smoke, and building or breaking pieces makes a third of the dust. " +
            "Smoke under a roof or between walls stays the same and still hurts.",
            "more FPS near many fires and while you build.",
            "only what you see: thinner smoke makes a fire harder to spot from afar."));
        PlantsGiveNoLight = c.Bind(GameplayChanges, "Glowing Plants Give No Light", false, SettingText.OwnChange(
            "Glowing plants, mushrooms and saplings still glow, but they no longer light up the ground around them.",
            "more FPS where many of them grow.",
            "it is darker around them, so at night and in caves they no longer help you to see."));
        FewerBees = c.Bind(GameplayChanges, "Fewer Bees Around Beehives", false, SettingText.OwnChange(
            "Shows only a quarter of the bees around a beehive. The honey stays the same.",
            "more FPS near many beehives.",
            "only what you see: the hives look less busy."));
        ModLog.Verbose($"ModSettings.BindGameplay: {c.Count} setting(s) bound so far");
    }

    /// Expected outcome: all of [DebugLog] is bound.
    private static void BindDebug(ConfigFile c)
    {
        DebugLog = c.Bind("DebugLog", "Enable", false, SettingText.Of(
            "Writes detailed lines about everything the mod does to the BepInEx log. Costs FPS, so leave it off " +
            "while playing normally.",
            "with such a log a bug report can be solved much sooner."));
        CheckResults = c.Bind("DebugLog", "Compare Results With The Game", false, SettingText.Of(
            "For testing: several parts of the mod calculate a result and let the game calculate it too. A part that " +
            "gets another result than the game switches itself off and writes a warning. Costs FPS, so leave it off " +
            "while playing normally.",
            "you can prove on your own world that the mod changes nothing it should not change."));
        ModLog.Verbose($"ModSettings.BindDebug: {c.Count} setting(s) bound so far");
    }
}
