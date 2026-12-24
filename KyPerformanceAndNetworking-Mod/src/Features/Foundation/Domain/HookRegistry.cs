// HookRegistry.cs - Which feature owns which game method; a method never has two owners (FND-03).

using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>
///     Which feature owns which game method (FND-03). Two features never patch the same method separately: the second
///     one learns who was first. Features that share a method do it in one hub, which is the owner.
/// </summary>
internal sealed class HookRegistry
{
    private readonly Dictionary<string, string> _owners = new();

    internal int Count => _owners.Count;

    /// <summary>
    ///     Claims all game methods of a feature, or none. Expected outcome: an empty list; otherwise the methods that
    ///     belong to another feature, each with its owner, and nothing was claimed.
    /// </summary>
    /// <param name="feature">The plan's ID of the feature, for example NET-01.</param>
    /// <param name="methods">The game methods as Class.Method.</param>
    internal IReadOnlyList<string> Claim(string feature, IReadOnlyList<string> methods)
    {
        var taken = new List<string>();
        foreach (string method in methods)
        {
            if (_owners.TryGetValue(method, out string owner) && owner != feature)
            {
                taken.Add($"{method} belongs to {owner}");
            }
        }

        if (taken.Count == 0)
        {
            foreach (string method in methods)
            {
                _owners[method] = feature;
            }
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"HookRegistry.Claim: feature={feature}, methods={methods.Count}, taken={taken.Count}, " +
                            $"owned in total={_owners.Count}");
        }

        return taken;
    }

    /// <summary>Gives the feature's methods back. Expected outcome: how many it had.</summary>
    internal int Release(string feature)
    {
        string[] owned = _owners.Where(pair => pair.Value == feature).Select(pair => pair.Key).ToArray();
        foreach (string method in owned)
        {
            _owners.Remove(method);
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"HookRegistry.Release: feature={feature}, released={owned.Length}, left={_owners.Count}");
        }

        return owned.Length;
    }

    /// <summary>The owner of a game method, or null when nobody has it.</summary>
    internal string OwnerOf(string method)
    {
        _owners.TryGetValue(method, out string owner);
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"HookRegistry.OwnerOf: method={method} -> {RuleLog.Shown(owner)}");
        }

        return owner;
    }
}
