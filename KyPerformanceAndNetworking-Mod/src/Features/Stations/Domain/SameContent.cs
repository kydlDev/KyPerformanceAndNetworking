// SameContent.cs - Is the stored content of a chest still the one that was read last? (SIM-18)

namespace KyPerformanceAndNetworking.Features.Stations.Domain;

/// <summary>Is the stored content of a chest still the one that was read last (SIM-18)?</summary>
internal static class SameContent
{
    /// <summary>Expected outcome: true when both hold the same bytes; false when one is missing.</summary>
    internal static bool Is(byte[] known, byte[] stored)
    {
        bool same = known != null && stored != null && known.Length == stored.Length;
        same = same && (ReferenceEquals(known, stored) || HaveSameBytes(known, stored));

        if (RuleLog.Due("SameContent.Is", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SameContent.Is", RuleLog.DetailSeconds,
                $"SameContent.Is: known={known?.Length ?? 0}B, stored={stored?.Length ?? 0}B -> {same}");
        }

        return same;
    }

    private static bool HaveSameBytes(byte[] known, byte[] stored)
    {
        bool same = true;
        for (int i = 0; i < known.Length && same; i++)
        {
            same = known[i] == stored[i];
        }

        return RuleLog.Decision("SameContent.HaveSameBytes", same);
    }
}
