// OtherMods.cs - Does another mod add something to a game method that we would leave out for a while? (FND-05)

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Bootstrap;

namespace KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

/// <summary>
///     Does another mod add something to a game method that we would leave out for a while (FND-05)? Leaving out a call
///     also leaves out everything that hangs on it, so such a method is called as often as in the game then.
/// </summary>
internal static class OtherMods
{
    private static readonly Dictionary<string, bool> Known = new();

    /// <summary>Expected outcome: the same answer until the world is left; asked only once per method.</summary>
    internal static bool Use(Type type, string method)
    {
        string name = $"{type.Name}.{method}";
        if (!Known.TryGetValue(name, out bool used))
        {
            used = Look(AccessTools.Method(type, method), name);
            Known[name] = used;
        }

        if (RuleLog.Due("OtherMods.Use", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OtherMods.Use", RuleLog.DetailSeconds, $"OtherMods.Use: {name}, returns {used}");
        }

        return used;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"OtherMods.Forget: {Known.Count} method(s)");
        Known.Clear();
    }

    private static bool Look(MethodBase method, string name)
    {
        Patches patches = Harmony.GetPatchInfo(method);
        string[] owners = patches == null
            ? Array.Empty<string>()
            : patches.Owners.Where(owner => !owner.StartsWith(Plugin.ModGuid)).ToArray();
        if (owners.Length > 0)
        {
            ModLog.Info($"{name} is also used by {string.Join(", ", owners)}: it is called as often as in the game.");
        }

        ModLog.Verbose($"OtherMods.Look: {name}, returns {owners.Length} other owner(s)");
        return owners.Length > 0;
    }
}
