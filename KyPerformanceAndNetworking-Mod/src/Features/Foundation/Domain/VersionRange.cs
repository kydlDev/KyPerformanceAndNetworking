// VersionRange.cs - Which versions of this mod play together? Only the last number may differ (D-031).

// the game has a class Version of its own

using Numbers = System.Version;

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>
///     Which versions of this mod play together (D-031)? The first two numbers must be equal, the last may differ, so a
///     small repair on the server does not lock out a player who has the version before it.
/// </summary>
internal static class VersionRange
{
    /// <summary>
    ///     The oldest version the other side may have. Expected outcome: 1.4.0 for 1.4.2. Both sides ask for this, so
    ///     1.4.x and 1.5.x refuse each other whichever of them is the server.
    /// </summary>
    internal static string Oldest(string version)
    {
        string oldest = Numbers.TryParse(version, out Numbers known)
            ? $"{known.Major}.{known.Minor}.0"
            : version;
        return RuleLog.Decision("VersionRange.Oldest", oldest);
    }
}
