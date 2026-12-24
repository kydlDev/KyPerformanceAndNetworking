// RevisionRules.cs - The numbers that say which version of a record is newer (NET-23, FIX-27).

using System;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>The numbers that say which version of a record is newer (NET-23, FIX-27).</summary>
internal static class RevisionRules
{
    /// <summary>
    ///     Is the first owner number older than the second? They run over at 65,535, so the distance counts. Expected
    ///     outcome: false for equal numbers.
    /// </summary>
    internal static bool IsOlder(ushort first, ushort second)
    {
        return RuleLog.Decision("RevisionRules.IsOlder", unchecked((short)(first - second)) < 0);
    }

    /// <summary>A number that is newer than both sides' data.</summary>
    internal static uint Above(uint theirs, uint ours, uint step)
    {
        return RuleLog.Decision("RevisionRules.Above", Math.Max(theirs, ours) + step);
    }
}
