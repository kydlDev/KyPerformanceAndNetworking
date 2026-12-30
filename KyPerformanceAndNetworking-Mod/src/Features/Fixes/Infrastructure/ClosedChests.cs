// ClosedChests.cs - Mods that use a closed chest get what is in it now (FIX-33b).

using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Stations.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

/// <summary>
///     Mods that use a closed chest get what is in it now (FIX-33b). Mods that craft from chests or stock into them ask
///     the chest for its content without opening it, and that can be a second old: storing it again undoes what another
///     player did in between. The content is read again once a frame at most, because a mod holds the items it was
///     given until it is done. What is stored on old content all the same is counted, and the log names the mod.
/// </summary>
internal static class ClosedChests
{
    private static readonly AccessTools.FieldRef<Container, ZNetView> View =
        AccessTools.FieldRefAccess<Container, ZNetView>("m_nview");

    private static readonly AccessTools.FieldRef<Container, uint> LastRevision =
        AccessTools.FieldRefAccess<Container, uint>("m_lastRevision");

    private static readonly HashSet<Container> Asked = new();
    private static ConditionalWeakTable<Container, byte[]> _seen = new();
    private static int _frame;

    /// <summary>How often a chest was stored on old content since the world was opened.</summary>
    internal static int Overwritten { get; private set; }

    /// <summary>Somebody asks for the content of a chest.</summary>
    internal static void Renew(Container chest)
    {
        bool reads = IsFirstInFrame(chest) && IsClosed(chest);
        if (reads)
        {
            ClosedChestsFeature.Closed.Counter.Count(FreshContent.Renew(chest));
            See(chest);
        }

        if (RuleLog.Due("ClosedChests.Renew", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ClosedChests.Renew", RuleLog.DetailSeconds, $"ClosedChests.Renew: {chest.name}, {reads}");
        }
    }

    /// <summary>
    ///     A chest is about to be stored. Expected outcome: true when that undoes what somebody else did.
    /// </summary>
    internal static bool IsOld(Container chest)
    {
        bool old = false;
        if (IsClosed(chest))
        {
            ZDO record = View(chest).GetZDO();
            old = record.DataRevision != LastRevision(chest) && _seen.TryGetValue(chest, out byte[] seen) &&
                  !SameContent.Is(seen, record.GetByteArray(ZDOVars.s_items));
        }

        if (old)
        {
            Overwritten++;
            ModLog.Warn($"ClosedChests.IsOld: {chest.name} is stored with old content by {Caller()}, what another " +
                        $"player did in it just now is undone");
        }

        return RuleLog.Decision("ClosedChests.IsOld", old);
    }

    /// <summary>What is stored now is what everybody saw last.</summary>
    internal static void See(Container chest)
    {
        byte[] stored = IsClosed(chest) ? View(chest).GetZDO().GetByteArray(ZDOVars.s_items) : null;
        _seen.Remove(chest);
        if (stored != null)
        {
            _seen.Add(chest, stored);
        }

        if (RuleLog.Due("ClosedChests.See", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ClosedChests.See", RuleLog.DetailSeconds,
                $"ClosedChests.See: {chest.name}, {stored?.Length ?? -1} byte(s)");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"ClosedChests.Forget: {Overwritten} time(s) stored on old content");
        _seen = new ConditionalWeakTable<Container, byte[]>();
        Asked.Clear();
        Overwritten = 0;
    }

    private static bool IsFirstInFrame(Container chest)
    {
        if (_frame != Time.frameCount)
        {
            _frame = Time.frameCount;
            Asked.Clear();
        }

        return RuleLog.Decision("ClosedChests.IsFirstInFrame", Asked.Add(chest));
    }

    // the picture of a chest that is about to be built has no record; an open one belongs to who opened it
    private static bool IsClosed(Container chest)
    {
        ZNetView view = View(chest);
        return RuleLog.Decision("ClosedChests.IsClosed", view != null && view.IsValid() && !chest.IsInUse());
    }

    // only when it happened: the first one on the way here that is neither the game nor a part of the loader nor ours
    private static string Caller()
    {
        Assembly own = typeof(ClosedChests).Assembly;
        Assembly game = typeof(Container).Assembly;
        string name = new StackTrace(false).GetFrames()?.Select(frame => frame.GetMethod()?.DeclaringType?.Assembly)
            .Where(one => one != null && one != own && one != game).Select(one => one.GetName().Name)
            .FirstOrDefault(one => !one.StartsWith("Unity") && !one.StartsWith("Mono") && one != "mscorlib" &&
                                   one != "0Harmony");
        return RuleLog.Decision("ClosedChests.Caller", name ?? "the game");
    }
}
