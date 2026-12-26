// SameBytes.cs - Do two blocks of bytes say the same? (NET-32)

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>Do two blocks of bytes say the same (NET-32)?</summary>
internal static class SameBytes
{
    /// <summary>Expected outcome: false when one of them is missing.</summary>
    internal static bool Are(byte[] one, byte[] other)
    {
        bool same = one != null && other != null && one.Length == other.Length;
        for (int i = 0; same && i < one.Length; i++)
        {
            same = one[i] == other[i];
        }

        return RuleLog.Decision("SameBytes.Are", same);
    }
}
