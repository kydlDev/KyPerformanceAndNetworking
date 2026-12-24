// ContentMemory.cs - A chest reads its content again only when the content changed (SIM-18).

using System.Runtime.CompilerServices;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Stations.Domain;

namespace KyPerformanceAndNetworking.Features.Stations.Infrastructure;

/// <summary>
///     A chest reads its content again only when the content changed (SIM-18). The game reads it after any change of
///     the record, and the record of a ship or a cart changes all the time while it moves.
/// </summary>
internal static class ContentMemory
{
    private static readonly AccessTools.FieldRef<Container, ZNetView> View =
        AccessTools.FieldRefAccess<Container, ZNetView>("m_nview");

    private static readonly AccessTools.FieldRef<Container, uint> LastRevision =
        AccessTools.FieldRefAccess<Container, uint>("m_lastRevision");

    private static readonly AccessTools.FieldRef<Container, bool> IsReading =
        AccessTools.FieldRefAccess<Container, bool>("m_loading");

    private static ConditionalWeakTable<Container, byte[]> _known = new();

    /// <summary>
    ///     Expected outcome: true when the chest already shows what is stored, and counts as read. Otherwise the game
    ///     reads it; <paramref name="stored" /> is what it is going to read, or null when it will not.
    /// </summary>
    internal static bool IsUpToDate(Container chest, out byte[] stored)
    {
        ZDO record = View(chest).GetZDO();
        uint revision = record.DataRevision;
        bool willRead = revision != LastRevision(chest) && !chest.IsInUse();
        stored = willRead ? record.GetByteArray(ZDOVars.s_items) : null;
        bool same = willRead && _known.TryGetValue(chest, out byte[] known) && SameContent.Is(known, stored);
        if (same && !CheckMode.On)
        {
            LastRevision(chest) = revision;
        }

        if (willRead)
        {
            StationsFeature.Contents.Counter.Count(!same);
        }

        if (RuleLog.Due("ContentMemory.IsUpToDate", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ContentMemory.IsUpToDate", RuleLog.DetailSeconds,
                $"ContentMemory.IsUpToDate: {chest.name}, revision={revision}, will read={willRead}, same={same}");
        }

        return same;
    }

    internal static void Remember(Container chest, byte[] read)
    {
        _known.Remove(chest);
        _known.Add(chest, read);
        if (RuleLog.Due("ContentMemory.Remember", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ContentMemory.Remember", RuleLog.DetailSeconds,
                $"ContentMemory.Remember: {chest.name}, {read.Length}B");
        }
    }

    /// <summary>Somebody changed the content by hand: what was read last says nothing any more.</summary>
    internal static void Changed(Container chest)
    {
        bool byHand = !IsReading(chest);
        if (byHand)
        {
            _known.Remove(chest);
        }

        if (RuleLog.Due("ContentMemory.Changed", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ContentMemory.Changed", RuleLog.DetailSeconds,
                $"ContentMemory.Changed: {chest.name}, by hand={byHand}");
        }
    }

    /// <summary>What the chest holds now, as the game stores it; for check mode.</summary>
    internal static byte[] Pack(Container chest)
    {
        var package = new ZPackage();
        chest.GetInventory().Save(package);
        byte[] content = package.GetArray();
        ModLog.Verbose($"ContentMemory.Pack: {chest.name}, {content.Length}B");
        return content;
    }

    internal static bool IsStill(Container chest, byte[] before)
    {
        return RuleLog.Decision("ContentMemory.IsStill", SameContent.Is(before, Pack(chest)));
    }

    internal static void Forget()
    {
        ModLog.Verbose($"ContentMemory.Forget: world open={FeatureBook.InWorld}");
        _known = new ConditionalWeakTable<Container, byte[]>();
    }
}
