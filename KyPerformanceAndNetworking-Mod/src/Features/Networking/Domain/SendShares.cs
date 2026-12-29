// SendShares.cs - How much of a packet each kind of record gets (NET-05).

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     How much of a packet each kind of record gets (NET-05): Urgent, Fight, Actor, Interactive, World, Scenery, Late.
/// </summary>
internal static class SendShares
{
    private static readonly int[] Play = { 10, 8, 6, 3, 2, 1, 5 };
    private static readonly int[] Loading = { 3, 1, 1, 3, 12, 3, 3 };

    internal static int[] InPlay => Play;

    /// <summary>Somebody who is still loading needs the ground and the pieces he will stand on.</summary>
    internal static int[] WhileLoading => Loading;
}
