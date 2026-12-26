// SameValue.cs - Are two saved values the same? A list of bytes counts by what is in it (SAV-01).

using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.Saving.Infrastructure;

/// <summary>Are two saved values the same (SAV-01)? A list of bytes counts by what is in it.</summary>
internal sealed class SameValue<T> : IEqualityComparer<KeyValuePair<int, T>>
{
    internal static readonly SameValue<T> One = new();

    public bool Equals(KeyValuePair<int, T> x, KeyValuePair<int, T> y)
    {
        // for every value of every object of a save, so it says nothing
        bool same = x.Value is byte[] mine && y.Value is byte[] theirs
            ? mine.SequenceEqual(theirs)
            : EqualityComparer<T>.Default.Equals(x.Value, y.Value);
        return x.Key == y.Key && same;
    }

    public int GetHashCode(KeyValuePair<int, T> obj)
    {
        return obj.Key;
    }
}
