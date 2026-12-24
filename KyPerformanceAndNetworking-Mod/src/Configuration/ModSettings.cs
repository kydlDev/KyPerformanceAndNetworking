// ModSettings.cs - the player config entries and the dev-only Tunable values of the mod.

using BepInEx.Configuration;
using KydlCore.Common;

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

    internal static ConfigEntry<bool> EnableNetworking { get; private set; }

    internal static ConfigEntry<bool> EnableBuildings { get; private set; }

    internal static ConfigEntry<bool> EnableCreatures { get; private set; }

    internal static ConfigEntry<bool> EnableFigures { get; private set; }

    internal static ConfigEntry<bool> EnableFixes { get; private set; }

    internal static ConfigEntry<bool> EnableLoading { get; private set; }

    internal static ConfigEntry<bool> EnableSaving { get; private set; }

    internal static ConfigEntry<bool> EnableStations { get; private set; }

    // [Gameplay changes]
    internal static ConfigEntry<bool> FasterRoofChecks { get; private set; }

    // [Saving]
    internal static ConfigEntry<bool> FasterWorldSave { get; private set; }

    // [Networking]
    internal static ConfigEntry<int> UploadLimit { get; private set; }

    // no MenuKey: the mod's menu is a set of tabs in the KY hub (F6, KydlCore), see
    // src/Presentation/Hub/Registration/HubTabs.cs One functionality = one [General] switch "Enable <Category>"
    // (PROJECT_RULES 11), only when the mod has several of them, e.g.:
    //   public static ConfigEntry<bool> ColoursEnable; // bound in General as "Enable Colours" with the value of the
    //   old Colours Enable entry; on only when On && ColoursEnable.Value
    // [DebugLog]
    internal static ConfigEntry<bool> DebugLog { get; private set; }

    /// Is the mod switched on ([General] Enable Mod)? Off = inert: no effects; nothing built is removed.
    internal static bool On => EnableMod == null || EnableMod.Value;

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
        EnableNetworking = c.Bind("General", "Enable Networking", true,
            "Sends data to every player at a steady pace and uses fast connections better. Works on the server or " +
            "host for everyone, and on a client for what it sends.");
        EnableBuildings = c.Bind("General", "Enable Buildings", true,
            "Checks building pieces with less work and spreads the checks evenly. Helps in large bases.");
        EnableCreatures = c.Bind("General", "Enable Creatures", true,
            "Creatures find their targets with less work. They choose the same target as in the game.");
        EnableFigures = c.Bind("General", "Enable Figures", true,
            "Leaves out equipment, hair and animation work for players, creatures and armor stands that did not " +
                "change.");
        EnableFixes = c.Bind("General", "Enable Fixes", true,
            "Repairs small faults of the game: creatures that cannot die, errors of creatures that breed, slow " +
            "nights on slow servers, and feasts that show old portions.");
        EnableLoading = c.Bind("General", "Enable Loading", true,
            "Makes the nearest land first, creates objects as fast as your PC allows, and removes them over several " +
                "frames.");
        EnableSaving = c.Bind("General", "Enable Saving", true,
            "Everything other players changed is part of the next world save. Works on the server or host.");
        EnableStations = c.Bind("General", "Enable Stations", true,
            "Smelters make up for the time you were away in one go, and chests are read again only when their " +
            "content changed. They produce and hold the same as in the game.");
        FasterRoofChecks = c.Bind(GameplayChanges, "Faster Roof Checks", false,
            "Building pieces notice a new or a missing roof within seconds instead of minutes. This changes the " +
            "game: rain damage starts and stops sooner. Needs Enable Buildings.");
        FasterWorldSave = c.Bind("Saving", "Faster World Save", false,
            "A world save copies only what it writes, not the whole world. Works on the server or host. Still being " +
            "tested: keep a copy of your world when you switch it on. Needs Enable Saving.");
        UploadLimit = c.Bind("Networking", "Upload Limit", 1024, new ConfigDescription(
            "The most this PC sends to all players together, in kilobytes per second (128-20480). Set it a little " +
            "below your real upload speed when you host for many players.", new AcceptableValueRange<int>(128, 20480)));
        DebugLog = c.Bind("DebugLog", "Enable", false,
            "Writes detailed lines about everything the mod does to the BepInEx log (for bug reports). Leave off " +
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
