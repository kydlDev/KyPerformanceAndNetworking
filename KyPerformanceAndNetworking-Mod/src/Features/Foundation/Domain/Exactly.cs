// Exactly.cs - Is it the very same number as before? (FND-01)

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>
///     Is it the very same number as before (FND-01)? For values that are kept and looked up again, not for results of
///     a calculation: "nearly the same" would show an old health, an old support or an old place. A value that is not a
///     number is the same as itself.
/// </summary>
internal static class Exactly
{
    internal static bool Same(float one, float other)
    {
        return one.CompareTo(other) == 0;
    }

    internal static bool Same(double one, double other)
    {
        return one.CompareTo(other) == 0;
    }
}
