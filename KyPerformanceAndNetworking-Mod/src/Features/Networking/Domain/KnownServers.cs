// KnownServers.cs - The last servers that were joined over Steam (NET-34).

using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     The last servers that were joined over Steam (NET-34). Before every join the game asks an online service whether
///     the server is a crossplay one, and waits for the answer. For a server that was no crossplay one the last time
///     the question is left out once. When that join does not work, the server is forgotten and asked about again.
/// </summary>
internal sealed class KnownServers
{
    internal const int Most = 16;
    private readonly List<string> _servers = new();
    private string _tried;

    /// <summary>The newest first.</summary>
    internal IReadOnlyList<string> All => _servers;

    internal void Load(IEnumerable<string> servers)
    {
        _servers.Clear();
        _servers.AddRange(servers.Where(server => !string.IsNullOrWhiteSpace(server)).Distinct().Take(Most));
        RuleLog.Verbose($"KnownServers.Load: {_servers.Count} server(s)");
    }

    /// <summary>
    ///     The player joins this server. Expected outcome: true when the question can be left out; false for a server
    ///     that is not known, or when the last try without the question did not get him in.
    /// </summary>
    internal bool MaySkip(string server)
    {
        if (_tried == server)
        {
            _servers.Remove(server);
        }

        bool skips = _servers.Contains(server);
        _tried = skips ? server : null;
        return RuleLog.Decision("KnownServers.MaySkip", skips);
    }

    /// <summary>He is in, over Steam. Expected outcome: true when the list changed.</summary>
    internal bool Joined(string server)
    {
        _tried = null;
        bool changes = _servers.FirstOrDefault() != server;
        if (changes)
        {
            _servers.Remove(server);
            _servers.Insert(0, server);
            _servers.RemoveRange(System.Math.Min(Most, _servers.Count), System.Math.Max(0, _servers.Count - Most));
        }

        return RuleLog.Decision("KnownServers.Joined", changes);
    }
}
