// Plugin.cs - the BepInEx entry point of KyPerformanceAndNetworking (log, config, texts, features).

using System;
using System.IO;
using System.Reflection;
using BepInEx;
using KydlCore.Common;
using KyPerformanceAndNetworking.Bootstrap;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Core;
using KyPerformanceAndNetworking.Presentation.Console;
using KyPerformanceAndNetworking.Testing;
using KyPerformanceAndNetworking.Ui;
using UnityEngine;

// the assembly carries the mod version (Sonar S3904); a test keeps ModVersion = manifest.json
[assembly: AssemblyVersion(Plugin.ModVersion)]

namespace KyPerformanceAndNetworking.Bootstrap;

/// <summary>
///     KyPerformanceAndNetworking: smoother multiplayer and faster big bases. Entry point. Order in Awake matters: log
///     first, then the config (player settings), then text, then everything that uses them.
/// </summary>
[BepInPlugin(ModGuid, ModName, ModVersion)]
// HARD dependency on KydlCore (T-070): BepInEx loads KydlCore first and refuses to load this mod without it (or with an
// older one). The version here = the KydlCore version in manifest.json (a test checks it). Raise both together when the
// mod needs a newer KydlCore.
[BepInDependency("com.kydldev.KydlCore", "1.3.0")]
// Network compatibility (only the last number of the version may differ) comes from KydlCore's ServerSync, see
// ModSync.cs.
public sealed class Plugin : BaseUnityPlugin
{
    // ModGuid never changes after the first release. ModVersion = manifest.json version_number = newest CHANGELOG
    // heading (tests check it).
    internal const string ModGuid = "com.kydldev.KyPerformanceAndNetworking";
    internal const string ModName = "KyPerformanceAndNetworking";
    internal const string ModVersion = "1.0.0";
    internal const string BundleName = "kyperformanceandnetworking";

    private ModInstaller _installer;

    internal static Plugin Instance { get; private set; }

    /// This mod's AssetBundle (null while the mod has none yet: Unity has not built one).
    internal static AssetBundle Bundle { get; private set; }

    private void Awake()
    {
        Instance = this;
        ModLog.Init(Logger, ModName, () => ModSettings.DebugLog != null && ModSettings.DebugLog.Value);
        // the pure code logs through ModLog (PROJECT_RULES 8) ModSettings connects the switch: while the debug log is
        // off there is none, because it is asked so often
        RuleLog.Connect(ModLog.Verbose, RuleLog.DebugOn);
        ModLog.Info(ModName + " " + ModVersion + " loaded (dll built " +
                    File.GetLastWriteTime(typeof(Plugin).Assembly.Location).ToString("yyyy-MM-dd HH:mm:ss") +
                    ")");

        // the UI kit, its log, the input lock and the F6 hub belong to KydlCore: this mod sets no log sink / owner /
        // lock and has no menu key
        int shared;
        using (new OneWrite(Config))
        {
            ModSettings.Bind(Config);
            // the version check, and every admin-only setting is decided by the server
            shared = KyNetwork.ShareAdminOnly(ModSync.Sync, Config);
        }

        // the checkbox above [Gameplay changes]: the server tells every player what its own says (D-020)
        GameplayConsent.Connect(ModSync.Sync);
        // Ui. = KyPerformanceAndNetworking.Ui (the Unity project's views and texts, linked into the mod)
        Loc.Register(UiText.En);

        Bundle = KyBundles.Load(BundleName);
        // no patch is attached here: every patch belongs to a feature, which attaches and removes its own (FND-04) from
        // Install on KydlCore watches the config (also a file saved outside the game) and switches the features: no
        // Update, watcher or listener here
        _installer = new ModInstaller(Config);
        bool installed =
            _installer.Install(); // features + the mod's KY hub page (F6), started per their Enable switches
        // a comparison can start the game without single parts; a usual start names none
        NewParts.Begin(Environment.GetCommandLineArgs());
        // after the LAST Bind: the F6 / F1 texts of every setting come from English.json (KydlCore 1.3.0); the .cfg is
        // never edited
        KyConfigText.Register(Config);
        KyCommands.Add(new StatusCommand());
        ModLog.Verbose("Plugin: Awake finished (architecture " + Architecture.Tag +
                       ", " + shared + " server setting(s), installer " + (installed ? "ok" : "had failures") + ")");
    }

    private void OnDestroy()
    {
        if (_installer != null)
        {
            _installer.Uninstall();
            _installer = null;
        }

        ModLog.Verbose($"Plugin: destroyed, installer gone={_installer == null}");
    }
}
