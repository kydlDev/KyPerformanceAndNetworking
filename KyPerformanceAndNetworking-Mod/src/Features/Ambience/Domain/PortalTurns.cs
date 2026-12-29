// PortalTurns.cs - In which frames does a portal set its colour? (SIM-39)

using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Ambience.Domain;

/// <summary>In which frames does a portal set its colour (SIM-39)?</summary>
internal static class PortalTurns
{
    // in case somebody else changed the material: once in so many frames each portal does it anyway
    private const int EveryFrames = 128;

    /// <summary>Expected outcome: true while it fades, and now and then after that.</summary>
    internal static bool Must(int portal, bool connected, float faded, int frame)
    {
        bool settled = Exactly.Same(faded, connected ? 1f : 0f);
        bool turn = ((frame + portal) & (EveryFrames - 1)) == 0;
        return RuleLog.Decision("PortalTurns.Must", !settled || turn);
    }
}
