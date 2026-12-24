// CloudBlock.cs - How much memory the way of a file into the cloud needs (SAV-15).

using System;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Saving.Domain;

/// <summary>How much memory the way of a file into the cloud needs (SAV-15).</summary>
internal static class CloudBlock
{
    /// <summary>
    ///     Stands where the game reserves its block, on its saving thread. Expected outcome: never more than the file
    ///     has.
    /// </summary>
    /// <param name="most">The game's own block, which is also the most that may go in one piece.</param>
    /// <param name="data">The file.</param>
    internal static int Size(int most, byte[] data)
    {
        int size = data == null ? most : Math.Min(most, data.Length);
        if (RuleLog.Take("CloudBlock.Size", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"CloudBlock.Size: {most} bytes in the game, returns {size}");
        }

        return size;
    }
}
