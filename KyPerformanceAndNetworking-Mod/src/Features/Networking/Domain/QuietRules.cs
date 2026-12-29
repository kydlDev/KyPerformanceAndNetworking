// QuietRules.cs - May a tiny movement wait before it is told to the others? (NET-07)

using System;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     May a tiny movement wait before it is told to the others (NET-07)? Only on the PC that moves the thing.
/// </summary>
internal static class QuietRules
{
    /// <summary>Seconds between two messages about a thing that floats or rolls.</summary>
    internal const double LooseSeconds = 0.2d;

    /// <summary>Slower than this is standing still, in metres per second.</summary>
    internal const float StillSpeed = 0.1f;

    // metres and degrees nobody can see
    private const float SmallStep = 0.03f;
    private const float SmallTurn = 1.5f;

    /// <summary>Seconds between two messages about a bird or a fish that is far from every other player.</summary>
    internal const double FarSeconds = 0.4d;

    /// <summary>Metres to the nearest other player from which a bird or a fish counts as far.</summary>
    internal const float FarMetres = 40f;

    /// <summary>Metres to the nearest other player from which nobody else sees a creature move.</summary>
    internal const float UnseenMetres = 100f;

    /// <summary>Seconds between two messages about a creature nobody else sees (MOT-09).</summary>
    internal const double UnseenSeconds = 0.25d;

    // spreads the creatures over the time, so not all of them are told in the same frame
    private const double Spread = 0.618d;

    /// <summary>Degrees a creature leans differently before the others are told.</summary>
    internal const float TiltStep = 1f;

    // a jump or a push is told at once
    private const float BigStep = 0.5f;
    private const float BigPush = 1.5f;

    /// <summary>An item or a fish: five times a second is enough, but a push is told at once.</summary>
    /// <param name="seconds">Since it was told last.</param>
    /// <param name="moved">Metres since then.</param>
    /// <param name="faster">How much its speed changed since then.</param>
    internal static bool TellsLoose(double seconds, float moved, float faster)
    {
        bool result = seconds >= LooseSeconds || moved >= BigStep || faster >= BigPush;
        return RuleLog.Decision("QuietRules.TellsLoose", result);
    }

    /// <summary>
    ///     A bird: far from everybody else a few times a second are enough (NET-45). Expected outcome: true whenever
    ///     another player is near, because its speed is not told and he would see it jump.
    /// </summary>
    /// <param name="seconds">Since it was told last.</param>
    /// <param name="metres">To the nearest other player.</param>
    internal static bool TellsBird(double seconds, float metres)
    {
        return RuleLog.Decision("QuietRules.TellsBird", metres < FarMetres || seconds >= FarSeconds);
    }

    /// <summary>A fish: like every loose thing, and less often when it is far from everybody else (NET-45).</summary>
    /// <param name="seconds">Since it was told last.</param>
    /// <param name="moved">Metres since then.</param>
    /// <param name="faster">How much its speed changed since then; on the hook it is pulled.</param>
    /// <param name="metres">To the nearest other player.</param>
    internal static bool TellsFish(double seconds, float moved, float faster, float metres)
    {
        bool waits = metres >= FarMetres && seconds < FarSeconds && faster < BigPush;
        return RuleLog.Decision("QuietRules.TellsFish", !waits && TellsLoose(seconds, moved, faster));
    }

    /// <summary>
    ///     How a creature leans on uneven ground (NET-44). Expected outcome: true when the others can see a difference,
    ///     or when it stands upright again.
    /// </summary>
    /// <param name="degrees">Between now and what the others know.</param>
    /// <param name="upright">Does it stand exactly upright now?</param>
    /// <param name="toldUpright">Do the others think so already?</param>
    internal static bool TellsTilt(float degrees, bool upright, bool toldUpright)
    {
        return RuleLog.Decision("QuietRules.TellsTilt", degrees >= TiltStep || (upright && !toldUpright));
    }

    /// <summary>
    ///     Is it the turn of a creature nobody else sees (MOT-09)? Without any memory, so its place, its speed and how
    ///     it leans are told in the same moment. Expected outcome: true once in every quarter of a second.
    /// </summary>
    /// <param name="now">Seconds.</param>
    /// <param name="step">Seconds since the last question.</param>
    /// <param name="number">Any number of its own.</param>
    internal static bool IsTurn(double now, double step, int number)
    {
        double at = now / UnseenSeconds + number * Spread;
        return RuleLog.Decision("QuietRules.IsTurn", Math.Floor(at) > Math.Floor(at - step / UnseenSeconds));
    }

    /// <summary>
    ///     A creature: only trembling on the spot may wait. Expected outcome: true for anything that fights or moves,
    ///     and once more when it has stopped, because the others guess on with the last speed they know.
    /// </summary>
    /// <param name="busy">Does it fight, is it alerted or ridden?</param>
    /// <param name="moved">Metres since it was told last.</param>
    /// <param name="turned">Degrees since then.</param>
    /// <param name="speed">Its speed now.</param>
    /// <param name="toldSpeed">The speed the others know.</param>
    internal static bool TellsCreature(bool busy, float moved, float turned, float speed, float toldSpeed)
    {
        bool runs = speed >= StillSpeed || toldSpeed >= StillSpeed;
        bool result = busy || runs || moved >= SmallStep || turned >= SmallTurn;
        return RuleLog.Decision("QuietRules.TellsCreature", result);
    }

    /// <summary>
    ///     The speed of a creature, as it is stored for the others. Expected outcome: true when the difference to the
    ///     stored one can be seen, or it stands still now and that is not stored yet.
    /// </summary>
    internal static bool TellsSpeed(float speed, float change, float toldSpeed)
    {
        bool result = change >= StillSpeed || (speed < StillSpeed && toldSpeed > 0f);
        return RuleLog.Decision("QuietRules.TellsSpeed", result);
    }
}
