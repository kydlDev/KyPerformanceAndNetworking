// PlaceNews.cs - Must the server hear now where the player is? (NET-29)

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     Must the server hear now where the player is (NET-29)? The game tells it every two seconds. After a portal the
///     server goes on sending the old place until then.
/// </summary>
internal static class PlaceNews
{
    /// <summary>Two zones. On foot and by ship the game's two seconds are enough.</summary>
    internal const float FarMetres = 128f;

    /// <summary>Expected outcome: true after a jump, for example through a portal.</summary>
    /// <param name="metres">From the place the server knows.</param>
    internal static bool TellsNow(float metres)
    {
        return RuleLog.Decision("PlaceNews.TellsNow", metres >= FarMetres);
    }
}
