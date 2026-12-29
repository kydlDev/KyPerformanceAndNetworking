// StoreRules.cs - Which stored files go when there are too many (FND-12).

using System;
using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>Which stored files go when there are too many (FND-12).</summary>
internal static class StoreRules
{
    /// <summary>Expected outcome: the ones not used for the longest time, until the rest has room.</summary>
    internal static List<string> Surplus(IEnumerable<(string Name, long Bytes, DateTime Used)> files, long most)
    {
        long sum = 0L;
        var surplus = new List<string>();
        foreach ((string name, long bytes, DateTime _) in files.OrderByDescending(file => file.Used))
        {
            sum += bytes;
            if (sum > most)
            {
                surplus.Add(name);
            }
        }

        return surplus;
    }
}
