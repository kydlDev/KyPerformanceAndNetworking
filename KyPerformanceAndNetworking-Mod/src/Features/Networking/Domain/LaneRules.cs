// LaneRules.cs - Which message may go before all others, on a lane of its own (NET-13).

using System;
using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     Which message may go before all others, on a lane of its own (NET-13). Two lanes do not keep the order between
///     each other, so only messages that no other one depends on: the sign of life, and reports of this mod.
/// </summary>
internal static class LaneRules
{
    internal const int Usual = 0;
    internal const int Small = 1;
    private const int Number = 4;

    /// <param name="packet">
    ///     The number of the message, then its content; ours has a length and the ability first.
    /// </param>
    /// <param name="own">The number of this mod's messages.</param>
    /// <param name="alone">Abilities whose messages need no other one.</param>
    internal static int Of(byte[] packet, int own, ICollection<int> alone)
    {
        int name = packet.Length >= Number ? BitConverter.ToInt32(packet, 0) : own;
        bool ours = name == own && packet.Length >= Number * 3;
        bool small = name == 0 || (ours && alone.Contains(BitConverter.ToInt32(packet, Number * 2)));
        return RuleLog.Decision("LaneRules.Of", small ? Small : Usual);
    }
}
