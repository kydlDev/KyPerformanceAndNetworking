// SwingToll.cs - What the parts of a deposit would have cost by hand, in swings (EXT-02).

using System;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Mining.Domain;

/// <summary>
///     What the parts of a deposit would have cost by hand, in swings (EXT-02). A swing often hits several parts, so
///     the hits are added up and paid as whole swings.
/// </summary>
internal sealed class SwingToll
{
    private readonly int _partsPerSwing;
    private int _hits;
    private int _paid;

    /// <param name="partsPerSwing">How many parts the player's own swing hit.</param>
    internal SwingToll(int partsPerSwing)
    {
        _partsPerSwing = Math.Max(1, partsPerSwing);
        RuleLog.Verbose($"SwingToll: {_partsPerSwing} part(s) per swing");
    }

    /// <summary>Expected outcome: how often this tool must hit the part by hand; zero when it cannot break
    /// it.</summary>
    internal static int HitsFor(float health, float damage)
    {
        int hits = damage > 0f && health > 0f ? (int)Math.Ceiling(health / damage) : 0;
        RuleLog.Verbose($"SwingToll.HitsFor: {health:0.0} health, {damage:0.0} damage, returns {hits}");
        return hits;
    }

    /// <summary>A part broke. Expected outcome: the swings that are to be paid now, never too many together.</summary>
    internal int Pay(int hits)
    {
        _hits += hits;
        int due = _hits / _partsPerSwing - _paid;
        _paid += due;
        RuleLog.Verbose($"SwingToll.Pay: {hits} hit(s), returns {due} swing(s), {_paid} together");
        return due;
    }

    /// <summary>The deposit is done. Expected outcome: one more swing when some hits are not paid yet.</summary>
    internal int Rest()
    {
        int rest = _hits % _partsPerSwing > 0 ? 1 : 0;
        _hits = 0;
        _paid = 0;
        RuleLog.Verbose($"SwingToll.Rest: returns {rest}");
        return rest;
    }
}
