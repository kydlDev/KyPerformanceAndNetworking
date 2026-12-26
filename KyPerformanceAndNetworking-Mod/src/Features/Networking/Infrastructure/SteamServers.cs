// SteamServers.cs - A server that is known to be on Steam is joined without the crossplay question (NET-34).

using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using KydlCore.Common;
using KyPerformanceAndNetworking.Bootstrap;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     A server that is known to be on Steam is joined without the crossplay question (NET-34). The file holds a number
///     made from the address, not the address itself, so nobody reads it by accident in a file that was passed on.
/// </summary>
internal static class SteamServers
{
    private const string FileName = "steam-servers.txt";
    private const int Digits = 16;
    private const float LookSeconds = 2f;

    private static readonly KnownServers Known = new();
    private static string _asked;
    private static bool _loaded;
    private static float _nextLook;

    /// <summary>
    ///     The player joins the server at this address. Expected outcome: true when nobody must be asked.
    /// </summary>
    internal static bool Skips(string address)
    {
        if (!_loaded)
        {
            _loaded = true;
            Load();
        }

        _asked = NumberOf(address);
        bool skips = Known.MaySkip(_asked);
        NetworkingFeature.SteamJoins.Counter.Count(skips);
        ModLog.Verbose($"SteamServers.Skips: {Known.All.Count} known, returns {skips}");
        return skips;
    }

    /// <summary>Is the player in, and over Steam? Then the server is known from now on.</summary>
    internal static void Round(float now)
    {
        bool looks = _asked != null && now >= _nextLook;
        if (looks)
        {
            _nextLook = now + LookSeconds;
            if (!ZNet.instance.IsServer() && Player.m_localPlayer != null)
            {
                bool steam = ZNet.m_onlineBackend == OnlineBackendType.Steamworks;
                if (steam && Known.Joined(_asked))
                {
                    Save();
                }

                _asked = null;
            }
        }

        if (RuleLog.Due("SteamServers.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SteamServers.Round", RuleLog.DetailSeconds, $"SteamServers.Round: at {now:0}s, " +
                                                                       $"looks={looks}");
        }
    }

    // the world of a join that failed closes too, so what was tried must stay known
    internal static void Forget()
    {
        _nextLook = 0f;
        ModLog.Verbose($"SteamServers.Forget: {Known.All.Count} server(s) stay known");
    }

    private static string NumberOf(string address)
    {
        using var sha = SHA256.Create();
        byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(address));
        string number = string.Concat(bytes.Select(one => one.ToString("x2"))).Substring(0, Digits);
        ModLog.Verbose($"SteamServers.NumberOf: returns {number}");
        return number;
    }

    private static void Load()
    {
        string path = ModCache.File(Plugin.ModName, FileName);
        try
        {
            Known.Load(File.Exists(path) ? File.ReadAllLines(path) : new string[0]);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ModLog.Warn($"SteamServers.Load: joins the usual way - {ex.GetType().FullName}: {ex.Message}");
        }

        ModLog.Verbose($"SteamServers.Load: {Known.All.Count} server(s)");
    }

    private static void Save()
    {
        string path = ModCache.File(Plugin.ModName, FileName);
        try
        {
            File.WriteAllLines(path, Known.All);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ModLog.Warn($"SteamServers.Save: not remembered - {ex.GetType().FullName}: {ex.Message}");
        }

        ModLog.Verbose($"SteamServers.Save: {Known.All.Count} server(s)");
    }
}
