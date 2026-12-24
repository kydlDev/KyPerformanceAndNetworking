// GameplayConsent.cs - The checkbox above [Gameplay changes]: while it is off, nothing in the category works (D-020).

using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.ServerSync;
using KyPerformanceAndNetworking.Bootstrap;
using KyPerformanceAndNetworking.Features.Gameplay.Domain;

namespace KyPerformanceAndNetworking.Configuration;

/// <summary>
///     The checkbox above [Gameplay changes] (D-020): while it is off, nothing in the category works, whatever is
///     switched on there. It is a setting of this PC, never overwritten by a server. What the server's own checkbox
///     says comes as a second value, and that one counts for the changes the server decides.
/// </summary>
internal static class GameplayConsent
{
    private const string ServerValue = "GameplayUnderstood";

    private static readonly HashSet<ConfigEntryBase> ServerDecides = new();
    private static ConfigEntry<bool> _own;
    private static ConfigSync _sync;
    private static CustomSyncedValue<bool> _server;

    private static bool Own => _own != null && _own.Value;

    // before the connection to KydlCore is made there is only this PC
    private static bool OwnWorld => _sync == null || _sync.IsSourceOfTruth;

    private static bool Server => _server != null && _server.Value;

    /// <summary>May this change of the gameplay act? Expected outcome: false while the checkbox that counts is
    /// off.</summary>
    internal static bool Allows(ConfigEntryBase change)
    {
        bool serverDecides = ServerDecides.Contains(change);
        bool allows = ConsentRules.Allows(serverDecides, OwnWorld, Own, Server);
        if (RuleLog.Due("GameplayConsent.Allows", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GameplayConsent.Allows", RuleLog.DetailSeconds,
                $"GameplayConsent.Allows: {change.Definition.Key}, returns {allows} - server " +
                $"decides={serverDecides}, own world={OwnWorld}, own={Own}, server={Server}");
        }

        return allows;
    }

    /// <summary>
    ///     Once after the last Bind. Expected outcome: the number of changes the server decides, all changes watched.
    /// </summary>
    internal static int Use(ConfigEntry<bool> own, ConfigFile file)
    {
        _own = own;
        ServerDecides.Clear();
        foreach (ConfigEntry<bool> change in file.Select(pair => pair.Value).OfType<ConfigEntry<bool>>()
                     .Where(entry => entry != own && entry.Definition.Section == own.Definition.Section))
        {
            if (KyNetworkRules.IsAdminOnly(change.Description.Tags))
            {
                ServerDecides.Add(change);
            }

            change.SettingChanged += (_, _) => OnChangeSwitched(change);
            Hint(change);
        }

        ModLog.Verbose($"GameplayConsent.Use: returns {ServerDecides.Count} change(s) of the server, own={own.Value}");
        return ServerDecides.Count;
    }

    /// <summary>
    ///     Once in Awake, after the settings are shared. Expected outcome: true, and from now on the server tells every
    ///     player what its checkbox says.
    /// </summary>
    internal static bool Connect(ConfigSync sync)
    {
        _sync = sync;
        _server = new CustomSyncedValue<bool>(sync, ServerValue, Own);
        _server.ValueChanged += (_, _) => OnServerValue();
        _sync.SourceOfTruthChanged += (_, _) => OnWorldChanged();
        _own.SettingChanged += (_, _) => OnOwnChanged();
        bool connected = _server.Value == Own;
        ModLog.Verbose($"GameplayConsent.Connect: returns {connected} - own={Own}, server={Server}");
        return connected;
    }

    // on the server: an admin who plays there said yes or no; on a client: the server's answer
    private static void OnServerValue()
    {
        ModLog.Verbose($"GameplayConsent.OnServerValue: own world={OwnWorld}, own={Own}, server={Server}");
        if (!OwnWorld)
        {
            Refresh();
        }
        else if (_own.Value != _server.Value)
        {
            ModLog.State("gameplay changes understood", _own.Value.ToString(), _server.Value.ToString(),
                "an admin decided it for this server");
            _own.Value = _server.Value;
        }
        else
        {
            // our own answer comes back: nothing changed
        }
    }

    // after a server was left the checkbox of this PC counts again for everything
    private static void OnWorldChanged()
    {
        ModLog.Verbose($"GameplayConsent.OnWorldChanged: own world={OwnWorld}, own={Own}, server={Server}");
        if (OwnWorld && _server.Value != _own.Value)
        {
            _server.Value = _own.Value;
        }

        Refresh();
    }

    // the features themselves are switched by KydlCore, which hears of every changed setting
    private static void OnOwnChanged()
    {
        bool counts = ConsentRules.CountsForServer(OwnWorld, _sync.IsAdmin);
        ModLog.State("gameplay changes understood", (!Own).ToString(), Own.ToString(),
            $"checkbox of this PC, counts for the server={counts}");
        if (counts && _server.Value != _own.Value)
        {
            _server.Value = _own.Value;
        }
    }

    private static void OnChangeSwitched(ConfigEntry<bool> change)
    {
        bool tells = _sync != null && !ConfigSync.ProcessingServerUpdate && ServerDecides.Contains(change) &&
                     ConsentRules.TellsServer(change.Value, OwnWorld, _sync.IsAdmin, Own, Server);
        ModLog.Verbose($"GameplayConsent.OnChangeSwitched: {change.Definition.Key}={change.Value}, tells the " +
                       $"server={tells}");
        if (tells)
        {
            _server.Value = true;
        }

        Hint(change);
    }

    private static void Hint(ConfigEntry<bool> change)
    {
        bool waits = change.Value && !Allows(change);
        ModLog.Verbose($"GameplayConsent.Hint: {change.Definition.Key}, waits={waits}");
        if (waits)
        {
            ModLog.Info($"\"{change.Definition.Key}\" is switched on but does nothing yet: first switch on " +
                        $"\"{_own.Definition.Key}\" at the top of [{_own.Definition.Section}].");
        }
    }

    private static void Refresh()
    {
        ModInstaller installer = ModInstaller.Current;
        bool refreshed = installer != null && installer.Refresh();
        ModLog.Verbose($"GameplayConsent.Refresh: installer={installer != null}, refreshed={refreshed}");
    }
}
