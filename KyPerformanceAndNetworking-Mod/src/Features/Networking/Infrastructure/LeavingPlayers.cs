// LeavingPlayers.cs - A player who leaves does not stop the server (NET-26).

using System.Threading;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     A player who leaves does not stop the server (NET-26). The game sleeps a tenth of a second for every connection
///     that ends, so the last data can go out; everybody else stands still. While the server goes on, the connection
///     sends its last data in the background instead. On the way out of the game everything is as before.
/// </summary>
internal static class LeavingPlayers
{
    /// <summary>Stands where the game sleeps.</summary>
    internal static void Pause(int milliseconds)
    {
        bool waits = !Serving();
        NetworkingFeature.Leavers.Counter.Count(waits);
        ModLog.Verbose($"LeavingPlayers.Pause: {milliseconds} ms, waits={waits}");
        if (waits)
        {
            Thread.Sleep(milliseconds);
        }
    }

    /// <summary>May the connection finish in the background? Stands where the game says no.</summary>
    internal static bool MayFinish()
    {
        bool may = Serving();
        ModLog.Verbose($"LeavingPlayers.MayFinish: returns {may}");
        return may;
    }

    private static bool Serving()
    {
        bool result = ZNet.instance != null && ZNet.instance.IsServer() && Game.instance != null &&
                      !Game.instance.IsShuttingDown();
        return RuleLog.Decision("LeavingPlayers.Serving", result);
    }
}
