// QuietRules.cs - May a tiny movement wait before it is told to the others? (NET-07)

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
