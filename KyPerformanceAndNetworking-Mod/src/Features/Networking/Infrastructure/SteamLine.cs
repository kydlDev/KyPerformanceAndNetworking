// SteamLine.cs - Finds the Steam connection behind a player's connection (NET-03).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>Finds the Steam connection behind a player's connection (NET-03).</summary>
internal static class SteamLine
{
    // other mods can put their own connection around the real one, even several
    private const int MostWrappers = 4;
    private static readonly Dictionary<Type, FieldInfo> Inner = new();

    /// <summary>
    ///     The Steam connection behind a player's connection. Expected outcome: null for a crossplay one.
    /// </summary>
    internal static ZSteamSocket Of(ISocket socket)
    {
        ISocket at = socket;
        for (int i = 0; i < MostWrappers && at != null && at is not ZSteamSocket; i++)
        {
            at = InnerOf(at.GetType())?.GetValue(at) as ISocket;
        }

        var steam = at as ZSteamSocket;
        if (RuleLog.Due("SteamLine.Of", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SteamLine.Of", RuleLog.DetailSeconds, $"SteamLine.Of: steam={steam != null}");
        }

        return steam;
    }

    private static FieldInfo InnerOf(Type wrapper)
    {
        if (!Inner.TryGetValue(wrapper, out FieldInfo field))
        {
            field = AccessTools.GetDeclaredFields(wrapper)
                .FirstOrDefault(found => !found.IsStatic && typeof(ISocket).IsAssignableFrom(found.FieldType));
            Inner[wrapper] = field;
            ModLog.Verbose($"SteamLine.InnerOf: {wrapper.Name} holds {(field == null ? "<none>" : field.Name)}");
        }

        if (RuleLog.Due("SteamLine.InnerOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SteamLine.InnerOf", RuleLog.DetailSeconds, $"SteamLine.InnerOf: known={field != null}");
        }

        return field;
    }
}
