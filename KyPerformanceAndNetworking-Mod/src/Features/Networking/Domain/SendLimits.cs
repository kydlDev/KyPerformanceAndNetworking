// SendLimits.cs - How long may a change of each kind wait before it goes to the front? (NET-05)

using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>How long may a change of each kind wait before it goes to the front (NET-05)?</summary>
internal static class SendLimits
{
    // seconds for Urgent, Fight, Actor, Interactive, World, Scenery
    private static readonly float[] Longest = { 0.5f, 0.5f, 1f, 3f, 6f, 20f };

    /// <param name="kind">What it is.</param>
    /// <param name="known">Was it sent to this player before? What is new for him waits in line with its kind.</param>
    /// <param name="waited">Seconds since it was sent the last time.</param>
    internal static SendClass Of(SendClass kind, bool known, float waited)
    {
        SendClass now = known && kind != SendClass.Urgent && waited > Longest[(int)kind] ? SendClass.Late : kind;
        if (RuleLog.Due("SendLimits.Of", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendLimits.Of", RuleLog.DetailSeconds, $"SendLimits.Of: {kind}, known={known}, waited " +
                $"{waited:0.0}s, returns {now}");
        }

        return now;
    }
}
