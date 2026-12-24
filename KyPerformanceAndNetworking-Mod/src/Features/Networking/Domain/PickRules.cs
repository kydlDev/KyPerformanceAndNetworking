// PickRules.cs - Which player takes care of a bush or a mushroom? (OWN-08)

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     Which player takes care of a bush or a mushroom (OWN-08)? Who stands in front of it, so that picking has no
///     delay. The gap between both distances keeps two players who walk side by side from passing it to and fro.
/// </summary>
internal static class PickRules
{
    /// <summary>From here on a player may pick it in a moment.</summary>
    internal const float Near = 12f;

    /// <summary>As long as its owner is nearer than this, he keeps it.</summary>
    internal const float Away = 24f;

    internal static bool ChangesHands(float distance, float ownersDistance)
    {
        return RuleLog.Decision("PickRules.ChangesHands", distance < Near && ownersDistance > Away);
    }
}
