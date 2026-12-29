// ToolInHand.cs - While the player builds, the blocks around him show their single pieces (REN-16).

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     While the player builds, the blocks around him show their single pieces (REN-16). The joined models are kept, so
///     they are back at once when he puts the tool away.
/// </summary>
internal static class ToolInHand
{
    private const float Metres = 24f;

    internal static void Round(float now)
    {
        bool builds = Player.m_localPlayer != null && Player.m_localPlayer.InPlaceMode();
        FarBuildings.ToolReach = builds ? Metres : 0f;
        BuildViewFeature.Tool.Counter.Count(builds);
        RuleLog.Decision("ToolInHand.Round", builds);
    }

    internal static void Forget()
    {
        RuleLog.Decision("ToolInHand.Forget", FarBuildings.ToolReach);
        FarBuildings.ToolReach = 0f;
    }
}
