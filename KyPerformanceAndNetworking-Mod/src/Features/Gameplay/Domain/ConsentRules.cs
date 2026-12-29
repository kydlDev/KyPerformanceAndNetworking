// ConsentRules.cs - Whose yes counts for a change of the gameplay: the player's own or the server's (D-020)?

namespace KyPerformanceAndNetworking.Features.Gameplay.Domain;

/// <summary>
///     Whose yes counts for a change of the gameplay (D-020)? Nothing in the category works before somebody said that
///     he knows what it means: the admin for what the server decides, every player for what happens on his PC only.
/// </summary>
internal static class ConsentRules
{
    /// <summary>Expected outcome: true when the change may act on this PC.</summary>
    /// <param name="serverDecides">Is it a change the server decides for everybody?</param>
    /// <param name="ownWorld">Is this PC the server, the host, or not in a world of somebody else?</param>
    /// <param name="own">The checkbox on this PC.</param>
    /// <param name="server">The checkbox of the server.</param>
    internal static bool Allows(bool serverDecides, bool ownWorld, bool own, bool server)
    {
        return RuleLog.Decision("ConsentRules.Allows", serverDecides && !ownWorld ? server : own);
    }

    /// <summary>
    ///     Expected outcome: true when the checkbox on this PC also counts for the server: on the server itself, and
    ///     for an admin who plays there.
    /// </summary>
    internal static bool CountsForServer(bool ownWorld, bool admin)
    {
        return RuleLog.Decision("ConsentRules.CountsForServer", ownWorld || admin);
    }

    /// <summary>
    ///     An admin who said yes on his own PC switches a change of the server on. Expected outcome: true when the
    ///     server has to be told that he said yes, because its own checkbox is still off.
    /// </summary>
    internal static bool TellsServer(bool switchedOn, bool ownWorld, bool admin, bool own, bool server)
    {
        bool mayTell = !ownWorld && admin && own;
        return RuleLog.Decision("ConsentRules.TellsServer", switchedOn && mayTell && !server);
    }
}
