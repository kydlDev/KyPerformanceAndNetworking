// GrassRoom.cs - How long a list of grass has to be (C09).

namespace KyPerformanceAndNetworking.Features.Ambience.Domain;

/// <summary>
///     How long a list of grass has to be (C09): it begins small and doubles up to what the engine can draw.
/// </summary>
internal static class GrassRoom
{
    internal const int First = 64;
    internal const int Most = 1024;
    private const int Twice = 2;

    internal static int For(int now, int wanted)
    {
        int room = now < First ? First : now;
        while (room < wanted && room < Most)
        {
            room *= Twice;
        }

        // the game itself never asks for more than its own list has
        return RuleLog.Decision("GrassRoom.For", room < wanted ? wanted : room);
    }
}
