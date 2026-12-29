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
    private const int UsualUploadKb = 4096;
    private const int UsualGroundMetres = 32;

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

    internal static ConfigEntry<bool> FarBuildings { get; private set; }

    internal static ConfigEntry<bool> FastLane { get; private set; }

    internal static ConfigEntry<bool> LighterMenus { get; private set; }

    internal static ConfigEntry<bool> LighterSmeltersAndChests { get; private set; }

    internal static ConfigEntry<bool> LighterLightsAndSounds { get; private set; }

    internal static ConfigEntry<bool> CalmerMemoryCleanup { get; private set; }

    internal static ConfigEntry<bool> GameBugFixes { get; private set; }

    internal static ConfigEntry<bool> StepAside { get; private set; }

    // [Multiplayer]
    internal static ConfigEntry<int> UploadLimit { get; private set; }

    internal static ConfigEntry<bool> BestPlayerRunsCreatures { get; private set; }
    internal static ConfigEntry<bool> GroundFromServer { get; private set; }
    internal static ConfigEntry<bool> ServerRunsCreatures { get; private set; }
    internal static ConfigEntry<bool> LeanPackets { get; private set; }
    internal static ConfigEntry<bool> SmallMessagesFirst { get; private set; }
    internal static ConfigEntry<bool> CheaperReceiving { get; private set; }
    internal static ConfigEntry<int> ExtraServerAreas { get; private set; }

    internal static ConfigEntry<bool> PreparePortals { get; private set; }

    internal static ConfigEntry<bool> NewLandInSteps { get; private set; }
    internal static ConfigEntry<bool> LightPlaces { get; private set; }
    internal static ConfigEntry<bool> FasterNewWorlds { get; private set; }

    internal static ConfigEntry<bool> StillAnimalsRest { get; private set; }
    internal static ConfigEntry<bool> KeepWorldMaps { get; private set; }
    internal static ConfigEntry<bool> FasterOwnFields { get; private set; }
    internal static ConfigEntry<bool> LampsByTravel { get; private set; }
    internal static ConfigEntry<bool> WatchFilesLessOften { get; private set; }
    internal static ConfigEntry<bool> SmallGrassLists { get; private set; }
    internal static ConfigEntry<bool> EvenTileBorders { get; private set; }
    internal static ConfigEntry<bool> FollowGround { get; private set; }
    internal static ConfigEntry<bool> SkipEasyGuesses { get; private set; }
    internal static ConfigEntry<bool> LogOnAnotherCore { get; private set; }
    internal static ConfigEntry<bool> FasterShips { get; private set; }

    internal static ConfigEntry<bool> SaveAhead { get; private set; }

    // [Game start]
    internal static ConfigEntry<bool> SettingsFilesOnce { get; private set; }

    internal static ConfigEntry<bool> GoOnAfterModErrors { get; private set; }

    // [Memory]
    internal static ConfigEntry<bool> ReserveMemory { get; private set; }

    // [World saving]
    internal static ConfigEntry<bool> SaveOthersChanges { get; private set; }

    internal static ConfigEntry<bool> ShorterSaveFreeze { get; private set; }

    internal static ConfigEntry<bool> KeepMissingMods { get; private set; }

    internal static ConfigEntry<bool> NameSlowCauses { get; private set; }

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

    internal static ConfigEntry<bool> KeepHighGround { get; private set; }

    internal static ConfigEntry<int> GroundMetres { get; private set; }

    internal static ConfigEntry<bool> CorrectFarMarks { get; private set; }

    internal static ConfigEntry<bool> LessSmokeAndDust { get; private set; }

    internal static ConfigEntry<bool> PlantsGiveNoLight { get; private set; }

    internal static ConfigEntry<bool> FairShields { get; private set; }

    internal static ConfigEntry<bool> FairDefence { get; private set; }

    internal static ConfigEntry<bool> FewerBees { get; private set; }

    // no MenuKey: the mod's menu is a set of tabs in the KY hub (F6, KydlCore), see
    // src/Presentation/Hub/Registration/HubTabs.cs One functionality = one [General] switch "Enable <Category>"
    // (PROJECT_RULES 11), only when the mod has several of them, e.g.:
    //   public static ConfigEntry<bool> ColoursEnable; // bound in General as "Enable Colours" with the value of the
    //   old Colours Enable entry; on only when On && ColoursEnable.Value
    // [DebugLog]
    internal static ConfigEntry<bool> DebugLog { get; private set; }

    internal static ConfigEntry<bool> CheckResults { get; private set; }

    internal static ConfigEntry<bool> RepeatedLinesOnce { get; private set; }

    /// Is the mod switched on ([General] Enable Mod)? Off = inert: no effects; nothing built is removed.
    internal static bool On => EnableMod == null || EnableMod.Value;

    /// Does the player want our parts to make room for other mods that do the same?
    internal static bool StepsAside => StepAside != null && StepAside.Value;

    /// The gate of one feature (IFeature.IsEnabled): Enable Mod AND its own [General] Enable {Feature} (null = a mod
    /// with one feature: Enable Mod only). In [Gameplay changes] also the checkbox above the category. Read at call
    /// time, never cached, so a config change applies at once.
    internal static bool FeatureOn(ConfigEntry<bool> ownEnable)
    {
        bool on = On && (ownEnable == null || ownEnable.Value);
        if (on && ownEnable != null && ownEnable.Definition.Section == GameplayChanges)
        {
            on = GameplayConsent.Allows(ownEnable);
        }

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
        DrawingSettings.Bind(c);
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
        FollowDebugLog();
        DebugLog.SettingChanged += (_, _) => FollowDebugLog();
        ModLog.Verbose("Config: bound (Enable Mod " + EnableMod.Value + ", debug log " + DebugLog.Value + ")");
        return EnableMod != null && DebugLog != null;
    }

    // thousands of lines ask in every frame whether they are written: without a switch the answer is there at once
    private static void FollowDebugLog()
    {
        RuleLog.DebugOn = DebugLog.Value ? () => true : null;
        ModLog.Verbose($"ModSettings.FollowDebugLog: debug log={DebugLog.Value}");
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
            "Gear, hair and animations of players, creatures, armor stands and doors are only updated when something " +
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
            "What you cannot hear or see from where you stand is not calculated. Of many equal sounds, such as those " +
            "of a hundred torches, only the 16 nearest play. It sounds and looks the same.",
            "more FPS in bases with many fires and torches."));
        CalmerMemoryCleanup = c.Bind("General", "Enable Calmer Memory Cleanup", true, SettingText.Of(
            "The game's hourly cleanup waits for a loading screen, the menu or an empty server, and memory is tidied " +
            "up behind the loading screen instead of in play or in a fight. While the mods start it waits until the " +
            "main menu is there. What a world you left still used is given back.",
            "fewer short freezes, a faster game start with many mods, and memory that grows less in long sessions."));
        GameBugFixes = c.Bind("General", "Enable Game Bug Fixes", true, SettingText.Of(
            "Repairs small bugs of the game: things in cellars that are lifted through the floor, staying wet until " +
            "you log out, creatures that cannot die, crops that stop growing, areas that are filled twice after an " +
            "error, fires without sound, serpents that hang at low FPS, nights that take too long to sleep through " +
            "on a slow server, feasts that show the wrong number of portions, and a few more.",
            "the game does what it was made to do in these cases."));
        ModLog.Verbose($"ModSettings.BindGeneral: {c.Count} setting(s) bound so far");
        BindTrials(c);
    }

    private static void BindTrials(ConfigFile c)
    {
        NewLandInSteps = c.Bind("General", "Make New Land Step By Step", false, SettingText.Of(
            "Land nobody has been to gets all of its trees, bushes and stones in one frame. With this on they come " +
            "kind by kind within a tenth of a second, at exactly the same places. Land close to you is finished at " +
            "once. Works alone and for the player who hosts. Not proven yet, so try it in a world of its own first.",
            "fewer stutters while you explore."));
        FasterNewWorlds = c.Bind("General", "Faster First Visit Of A New World", false, SettingText.Of(
            "When a world is entered for the first time, the game looks for the spots of about 180 kinds of " +
            "villages, ruins and caves, one after the other. With this on it leaves out work that cannot change the " +
            "result. The same seed gives exactly the same world. Works for the player who hosts and on a server. Not " +
            "proven yet.",
            "a shorter wait the first time a new world is opened."));
        LightPlaces = c.Bind("General", "Lighter Villages And Dungeons", false, SettingText.Of(
            "Every village, ruin and dungeon room carries hidden copies of all its chests, doors and creatures that " +
            "the game never uses. With this on they are left out from the third one of a kind on, and the files of " +
            "places on your way are read a minute before you are there. It looks the same. Not proven yet.",
            "shorter freezes at villages and dungeons, and less memory."));
        KeepWorldMaps = c.Bind("General", "Keep World Map Pictures", false, SettingText.Of(
            "The picture of the world map stays in a cache folder, about 50 MB for each world and 512 MB at most, " +
            "and is read on your next visit instead of being calculated again. The log tells how long it took. " +
            "Deleting the folder is always safe. Not proven yet.",
            "a shorter wait when you join a world that you know."));
        FasterOwnFields = c.Bind("General", "Read Changed Objects Faster", false, SettingText.Of(
            "Building tools give pieces other values, such as more health. The game searches through every field of " +
            "such a piece when it appears; with this on each kind of piece is searched once. The values stay the " +
            "same. Not proven yet.",
            "bases that were made with building tools appear faster."));
        LampsByTravel = c.Bind("General", "Check Lamps Only When You Move", false, SettingText.Of(
            "In the game every lamp and fire asks once a second how far away you are. With this on it asks again " +
            "only when you went far enough to change the answer. Lamps fade in and out as before. Works while the " +
            "graphics settings do not limit the number of lamps. Not proven yet.",
            "less work in bases with many lamps, most of all while you stand still."));
        WatchFilesLessOften = c.Bind("General", "Check Settings Files Less Often", false, SettingText.Of(
            "Many mods watch their settings file for changes, and each of these folders is listed more than once a " +
            "second. With this on every five seconds. A change that you make in a settings file while the game runs " +
            "counts up to five seconds later. Not proven yet.",
            "less garbage with many mods."));
        SmallGrassLists = c.Bind("General", "Smaller Lists Of Grass", false, SettingText.Of(
            "Every kind of grass in every small patch of land has a list with room for 1,024 plants, 64 KB each. " +
            "With this on a list begins with room for 64 and grows when it is needed. The grass is the same. Not " +
            "proven yet.",
            "less memory in meadows and forests."));
        EvenTileBorders = c.Bind("General", "Even Ground At Tile Borders", false, SettingText.Of(
            "Hoe and pickaxe treat the points at the border of two pieces of land twice, which leaves a small ridge " +
            "in snow. With this each point is treated once. Not proven yet.",
            "no straight lines in dug and cleared ground."));
        FollowGround = c.Bind("General", "Follow The Ground Between Messages", false, SettingText.Of(
            "Players and creatures of others that are told about rarely go over hills and through valleys instead of " +
            "in a straight line. Only with Even Movement Of Other Players. Not proven yet.",
            "nobody sinks into a hill or floats above a valley."));
        SkipEasyGuesses = c.Bind("General", "Skip Places That Are Easy To Guess", false, SettingText.Of(
            "Who runs straight on is told about four times a second instead of twenty, and at once when he turns or " +
            "stops. Only with Fast Lane For Movement. Not proven yet.",
            "less traffic in a crowd."));
        LogOnAnotherCore = c.Bind("General", "Write The Log On Another Core", false, SettingText.Of(
            "Ordinary lines of LogOutput.log are written every two seconds by another processor core instead of at " +
            "once by the game. Warnings and errors are still written at once. After a crash the last two seconds of " +
            "ordinary lines can be missing, so leave it off when you want to report a crash. Not proven yet.",
            "fewer short freezes when mods write many lines or your disk is slow."));
        StillAnimalsRest = c.Bind("General", "Let Still Animals Rest", false, SettingText.Of(
            "With 20 or more creatures around you, those that have stood still for three seconds are looked after 12 " +
            "instead of 50 times a second. They are fully awake when a player comes within 8 metres, and at once " +
            "when they move, are pushed, hit, called or alerted. Hunger, healing and breeding stay the same. Not " +
            "proven yet.",
            "more FPS near large herds of tame animals."));
        StepAside = c.Bind("General", "Step Aside For Other Mods", false, SettingText.Of(
            "Off: this mod does all of its work, and when another performance mod changes the same part of the game, " +
            "that part of the other mod is switched off while you play. Its files and settings are not touched. " +
            "Where that could damage a world, such as saving, this mod steps aside. On: every part that another mod " +
            "also changes is left to that mod. The log names all of them.",
            "on helps when something looks or works wrong together with another performance mod."));
        ModLog.Verbose($"ModSettings.BindTrials: {c.Count} setting(s) bound so far");
    }

    /// Expected outcome: all of [Multiplayer] is bound.
    private static void BindMultiplayer(ConfigFile c)
    {
        UploadLimit = c.Bind("Multiplayer", "Upload Limit In KB Per Second", UsualUploadKb,
            new ConfigDescription(SettingText.Of(
                    "The most this PC uploads to all other players together, in kilobytes per second (128-20480). " +
                    "Only important when you host: set it a little below your real upload speed. 4096 KB per second " +
                    "is about 32 Mbit per second. Needs Enable Smoother Multiplayer.",
                    "a value that fits your line keeps it from filling up, which would delay everything for " +
                    "everybody."),
                new AcceptableValueRange<int>(128, 20480)));
        BestPlayerRunsCreatures = c.Bind("Multiplayer", "Best Player Runs Each Creature", false, SettingText.Of(
            "In the game the first player who comes near a creature calculates it for everybody, whatever his " +
            "connection or his PC is like. With this on the server gives it to the player with whom all others near " +
            "it see it best, never in the middle of a blow. For servers with two or more players. Only the server " +
            "needs the mod; with players who have it too it can also move creatures in a fight. Not tried in large " +
            "fights yet.",
            "creatures lag less for the group when one player has a slow PC or a bad connection."));
        GroundFromServer = c.Bind("Multiplayer", "Ground From The Server", false, SettingText.Of(
            "The server builds the land ahead of a travelling player and sends it to him. Needs the mod and this " +
            "setting on both sides. It costs traffic, so this is a trial. The first tiles are compared with your own " +
            "calculation, and after any difference nothing more is taken. Not proven yet.",
            "less waiting for new land on a PC with a slow processor."));
        ServerRunsCreatures = c.Bind("Multiplayer", "Server Runs Calm Creatures", false, SettingText.Of(
            "Only for a dedicated server. It calculates wild creatures that hunt nobody, and the ground and walls " +
            "around them. A creature that hunts a player is given to him at once. Tames, bosses, ships and spawners " +
            "stay with the players. When the server gets too slow for ten seconds, the players take over again. Only " +
            "the server needs the mod. Costs time on the server. Not proven yet.",
            "less work for the PCs of players where many creatures live."));
        ExtraServerAreas = c.Bind("Multiplayer", "Try Extra Areas On The Server", 0, new ConfigDescription(
            SettingText.Of(
                "A trial for Server Runs Calm Creatures (0-10). So many places with many creatures count as if a " +
                "player stood there, and the log tells twice a minute how long the frames of the server are. " +
                "Creatures there live on while nobody is near, so try it with a copy of your world. 0 = no trial.",
                "you see whether your server is strong enough for more players."),
            new AcceptableValueRange<int>(0, 10)));
        LeanPackets = c.Bind("Multiplayer", "Packets Without Extra Copies", false, SettingText.Of(
            "Only for Steam connections. Packets are handed to Steam and taken from it without a copy in between. " +
            "What is sent stays the same. Not proven yet.",
            "a little less work and memory for every packet, most of all on a server."));
        SmallMessagesFirst = c.Bind("Multiplayer", "Small Messages First", false, SettingText.Of(
            "Only for Steam connections, and only together with Packets Without Extra Copies. Signs of life and " +
            "small reports of this mod go before all other data that waits. Not proven yet.",
            "nobody is thrown out because his sign of life waited behind a lot of data."));
        CheaperReceiving = c.Bind("Multiplayer", "Cheaper Receiving", false, SettingText.Of(
            "Messages from others are handed on directly. Together with Packets Without Extra Copies a flood of them " +
            "is also read over several frames, in the same order. Not proven yet.",
            "fewer long frames when much data arrives at once."));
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
        FarBuildings = c.Bind("Multiplayer", "Group Changes Of Far Buildings", false, SettingText.Of(
            "Changes of buildings, chests, doors and fires more than 80 metres from a player wait up to 0.4 seconds, " +
            "so several of them go to him in one message. Nothing waits when he comes nearer. Only the server needs " +
            "it. An experiment that is not measured yet.",
            "less upload while a large base burns or is attacked."));
        PreparePortals = c.Bind("Multiplayer", "Prepare The Other Side Of Portals", false, SettingText.Of(
            "While you stand at a connected portal, your PC prepares the ground of the other side, and a server with " +
            "this on sends its objects as long as nothing around you is waiting. Uses a little more memory and " +
            "traffic.",
            "shorter loading screens at portals."));
        ModLog.Verbose($"ModSettings.BindMultiplayer: {c.Count} setting(s) bound so far");
    }

    /// Expected outcome: all of [Game start] and [Memory] is bound.
    private static void BindStart(ConfigFile c)
    {
        SettingsFilesOnce = c.Bind("Game start", "Write Settings Files Once", true, SettingText.Of(
            "While the game starts, most mods write their whole settings file again for every single setting. With " +
            "this on each file is written once when the main menu appears, and only if something in it is new. Takes " +
            "effect at the next start.",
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
        SaveAhead = c.Bind("World saving", "Prepare The World Save Ahead", false, SettingText.Of(
            "The automatic save of the world is prepared during the 20 seconds before it, with a millisecond or two " +
            "of each frame. The save itself still shows one single moment: what changes in between is copied again. " +
            "For the player who hosts and for servers. Needs Shorter Freeze During World Save. Not proven yet.",
            "a shorter freeze when a large world is saved."));
        ShorterSaveFreeze = c.Bind("World saving", "Shorter Freeze During World Save", true, SettingText.Of(
            "When the world is saved, only the areas that changed are copied, not the whole world. Only does " +
            "something on the server or host. The first save after a start is still copied by the game and compared " +
            "with ours; ours is only used when both are the same.",
            "a shorter freeze at every save, above all in large worlds."));
        SaveAtCalmMoment = c.Bind("World saving", "Save At A Calm Moment", true, SettingText.Of(
            "For the player who hosts: the automatic save waits until you stand still, sit, or have a menu or the " +
            "map open, three minutes at most and never in a fight. The map in your character file is packed quicker " +
            "for everybody, with the same content.",
            "the freeze of a save comes when it does not disturb you."));
        NameSlowCauses = c.Bind("Server", "Find Out What Makes Slow Frames", false, SettingText.Of(
            "The log names what made a frame of 80 milliseconds or longer: a mod, a cleanup of the memory, or saving " +
            "the world, and every ten minutes the mods that cost the most. Works on a server and in your own game. " +
            "Measuring costs a little itself, so switch it on while you search and off again afterwards.",
            "you see which mod to look at when a server stutters."));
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
        SlowMotionInsteadOfFreezes = c.Bind(
            GameplayChanges, "Slow Motion Instead Of Freezes", false, SettingText.OwnChange(
                "For slow PCs that join other players: when the game stays below 20 FPS for a moment, movement and " +
                "physics on your PC run in slight slow motion until it has recovered. Does nothing on the server, " +
                "for a host, or in single player.",
                "a stutter ends sooner instead of getting worse and worse.",
                "for these seconds you, and the creatures your PC runs, move slower than everybody else, so in a " +
                "fight you hit and dodge later."));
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
        TamesForgetHome = c.Bind(
            GameplayChanges, "Tamed Animals Forget Their Old Home", false, SettingText.ServerChange(
                "An animal you tame forgets the place it guarded in the wild. Animals that are tame already do so " +
                "when you order them to follow you.",
                "new tames stay where you lead them and also fight there.",
                "in the game some new tames walk back towards the place where you found them."));
        HarvestIntoInventory = c.Bind(
            GameplayChanges, "Harvested Crops Go Into Inventory", false, SettingText.ServerChange(
                "Crops you harvest go straight into your inventory. What does not fit or is too heavy falls to the " +
                "ground. When another player's PC takes care of the area, they fall to the ground as usual.",
                "no picking up after a harvest, and far fewer objects on the ground in large fields.",
                "harvesting is quicker than in the game, your inventory fills up by itself, and nobody else can pick " +
                "up what you harvested."));
        RaidsEndOnTime = c.Bind(GameplayChanges, "Raids End On Time", false, SettingText.ServerChange(
            "A raid ends when its time is over, also when all players ran away. In the game it waits for them to " +
            "come back. Raid creatures appear only inside the area of the raid.",
            "no raid that waits for you for hours, and none that spreads over the land around it.",
            "raids get easier: you can run away until the time is over, and then you miss what its creatures would " +
            "have dropped."));
        BindThings(c);
        BindLooks(c);
        ModLog.Verbose($"ModSettings.BindGameplay: {c.Count} setting(s) bound so far");
    }

    private static void BindThings(ConfigFile c)
    {
        MergeDroppedItems = c.Bind(GameplayChanges, "Merge Dropped Items", false, SettingText.ServerChange(
            "Equal items that lie within 4 meters of each other become one stack. The game itself does that only " +
            "with more than 200 items around.",
            "fewer objects after mining, woodcutting and raids, so more FPS and less network traffic, and less to " +
            "pick up.",
            "items you laid out next to each other, for decoration or to sort them, become one stack too, and an " +
            "item can jump up to 4 meters."));
        FairDefence = c.Bind(GameplayChanges, "Fair Blocks And Dodges With Delay", false, SettingText.ServerChange(
            "When a creature that another player's PC runs hits you, its blow needs a moment to reach you. With this " +
            "on your block and your dodge are judged for the moment in which it struck, up to 0.2 seconds back. Only " +
            "for blows of creatures, never between players. Needs Enable Smoother Multiplayer.",
            "a parry or a dodge in time also counts with a slow connection.",
            "with a slow connection you can parry and dodge a little more than in the game."));
        FairShields = c.Bind(GameplayChanges, "Fair Magic Shields", false, SettingText.ServerChange(
            "Magic shields, such as that of the Staff of Protection, lose only what would hurt you. In the game an " +
            "axe also takes its strength against wood off the shield, and a pickaxe that against rock. When a shield " +
            "on a friend breaks, the player who cast it gets the skill instead of the friend.",
            "shields hold as long as they say, and protecting others trains your Blood Magic.",
            "shields hold longer against axes and pickaxes. A caster without this mod gets no skill for shields on " +
            "players who have it."));
        KeepHighGround = c.Bind(GameplayChanges, "Keep High And Deep Ground", false, SettingText.ServerChange(
            "Ground can be raised or dug farther than the game's 8 meters, and ground that was changed that far with " +
            "another mod keeps its shape. The game cuts it off at 8 meters each time it loads. Every player needs " +
            "this mod, or the ground differs between you. When another mod changes this limit, that mod decides.",
            "deep cellars, moats and high walls of earth, and worlds built that way look as they were made.",
            "players without this mod see other ground than you and can be stuck in it. When you switch it off " +
            "again, the ground goes back to 8 meters, so buildings on it can float or end up buried."));
        GroundMetres = c.Bind(
            GameplayChanges, "Keep High And Deep Ground Up To Meters", UsualGroundMetres, SettingText.ServerNumber(
                "How many meters the ground may be raised or dug from where the world was made, while Keep High And " +
                "Deep Ground is on.",
                "you decide how far your players can go.",
                "a smaller number cuts off what was built beyond it.", new AcceptableValueRange<int>(8, 128)));
        CorrectFarMarks = c.Bind(
            GameplayChanges, "Correct Objects Loaded From Too Far Away", false, SettingText.ServerChange(
                "WARNING: this changes your saved world, and switching it off again does not undo it. Make a copy of " +
                "the world first. Some saved objects are wrongly marked as visible from afar, so they load long " +
                "before you are near them. With this on the server or host looks through the whole world once when " +
                "it starts and takes that mark away. Nothing is deleted or moved, and objects of missing mods are " +
                "left alone. The log says how many were found.",
                "faster loading and less network traffic in worlds that have many of these objects.",
                "such objects no longer show in the distance and appear only when you come closer, also those that " +
                "another mod marked on purpose."));
        ModLog.Verbose($"ModSettings.BindThings: {c.Count} setting(s) bound so far");
    }

    private static void BindLooks(ConfigFile c)
    {
        LessSmokeAndDust = c.Bind(GameplayChanges, "Less Smoke And Building Dust", false, SettingText.OwnChange(
            "Fires in the open make a third of the smoke, and building or breaking pieces makes a third of the dust. " +
            "Smoke under a roof or between walls stays the same and still hurts.",
            "more FPS near many fires and while you build.",
            "only what you see: thinner smoke makes a fire harder to spot from afar."));
        PlantsGiveNoLight = c.Bind(GameplayChanges, "Glowing Plants Give No Light", false, SettingText.OwnChange(
            "Glowing plants, mushrooms and saplings still glow, but they no longer light up the ground around them.",
            "more FPS where many of them grow.",
            "it is darker around them, so at night and in caves they no longer help you to see."));
        FasterShips = c.Bind(GameplayChanges, "Faster Ships", false, SettingText.ServerChange(
            "Sails pull one and a half times as strong. When the land ahead is not there yet, the ship goes on as in " +
            "the game until it is. This is a trial. Not proven yet.",
            "shorter journeys over the sea, for everybody on board.",
            "ships are faster than the game wants them to be, and new land comes in faster, which can cost frames."));
        FewerBees = c.Bind(GameplayChanges, "Fewer Bees Around Beehives", false, SettingText.OwnChange(
            "Shows only a quarter of the bees around a beehive. The honey stays the same.",
            "more FPS near many beehives.",
            "only what you see: the hives look less busy."));
        ModLog.Verbose($"ModSettings.BindLooks: {c.Count} setting(s) bound so far");
    }

    /// Expected outcome: all of [DebugLog] is bound.
    private static void BindDebug(ConfigFile c)
    {
        DebugLog = c.Bind("DebugLog", "Enable", false, SettingText.Of(
            "Writes detailed lines about everything the mod does to the BepInEx log. Costs FPS, so leave it off " +
            "while playing normally.",
            "with such a log a bug report can be solved much sooner."));
        RepeatedLinesOnce = c.Bind("DebugLog", "Write Repeated Errors Once", true, SettingText.Of(
            "A warning or error of the game or of a mod that comes again and again is written in full the first " +
            "time. After that it is only counted, and once a minute the log says how often it came. A line with " +
            "another text or from another place in the code is a new one.",
            "a log you can read, and no stutter when a fault comes thousands of times."));
        CheckResults = c.Bind("DebugLog", "Compare Results With The Game", false, SettingText.Of(
            "For testing: several parts of the mod calculate a result and let the game calculate it too. A part that " +
            "gets another result than the game switches itself off and writes a warning. Costs FPS, so leave it off " +
            "while playing normally.",
            "you can prove on your own world that the mod changes nothing it should not change."));
        ModLog.Verbose($"ModSettings.BindDebug: {c.Count} setting(s) bound so far");
    }
}
