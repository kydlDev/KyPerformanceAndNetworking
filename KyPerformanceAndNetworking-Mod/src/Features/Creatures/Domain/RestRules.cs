// RestRules.cs - May the body of an animal that stands still be looked after less often? (SIM-06b)

namespace KyPerformanceAndNetworking.Features.Creatures.Domain;

/// <summary>
///     May the body of an animal that stands still be looked after less often (SIM-06b)? Only in a herd, only when
///     nothing happens around it, and the time in between is added, so hunger and healing stay right.
/// </summary>
internal static class RestRules
{
    /// <summary>With fewer creatures than this nothing is saved worth mentioning.</summary>
    internal const int Herd = 20;

    /// <summary>It has to stand still for so long first, in seconds.</summary>
    internal const float StillSeconds = 3f;

    /// <summary>With a player so near every animal is fully awake, in metres.</summary>
    internal const float AwakeMetres = 8f;

    /// <summary>A resting body has its turn in every fourth step, less than a tenth of a second later.</summary>
    internal const int Steps = 4;

    /// <summary>Slower than this is standing still, in metres per second.</summary>
    internal const float StillSpeed = 0.05f;

    internal static bool MayRest(int creatures, float stillFor, bool playerNear)
    {
        return RuleLog.Decision("RestRules.MayRest", creatures >= Herd && stillFor >= StillSeconds && !playerNear);
    }

    /// <summary>Is it its turn? The herd is spread over the steps.</summary>
    /// <param name="step">The number of the physics step.</param>
    /// <param name="number">Any number of the animal.</param>
    internal static bool IsTurn(int step, int number)
    {
        return RuleLog.Decision("RestRules.IsTurn", ((step + number) & (Steps - 1)) == 0);
    }
}
