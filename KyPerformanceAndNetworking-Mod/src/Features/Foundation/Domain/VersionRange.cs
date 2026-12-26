// VersionRange.cs - Which versions of this mod play together? Those with the same first number (D-030).

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>
///     Which versions of this mod play together (D-030)? Those with the same first number, so that a player with an
///     older or newer copy is not locked out after an update of the server. What both sides can do, they tell each
///     other.
/// </summary>
internal static class VersionRange
{
    /// <summary>
    ///     The oldest version the other side may have. Expected outcome: 1.0.0 for 1.4.2. Both sides ask for this, so a
    ///     1.x and a 2.x refuse each other whichever of them is the server.
    /// </summary>
    internal static string Oldest(string version)
    {
        // the game has a class Version of its own
        string oldest = System.Version.TryParse(version, out System.Version known) ? $"{known.Major}.0.0" : version;
        return RuleLog.Decision("VersionRange.Oldest", oldest);
    }
}
