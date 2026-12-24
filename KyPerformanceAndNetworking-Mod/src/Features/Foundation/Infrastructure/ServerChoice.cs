// ServerChoice.cs - May a change of the gameplay act in this world? Only when its server has the mod (rule of OPT).

using KydlCore.Common;
using KyPerformanceAndNetworking.Configuration;

namespace KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

/// <summary>
///     May a change of the gameplay act in this world? The server decides for everybody (plan file 13), so on a server
///     without this mod the answer is no, whatever the player's own setting says.
/// </summary>
internal static class ServerChoice
{
    internal static bool Allows
    {
        get
        {
            bool allowed = ZNet.instance != null &&
                           (ZNet.instance.IsServer() || !ModSync.Sync.IsSourceOfTruth);
            if (RuleLog.Due("ServerChoice.Allows", RuleLog.DetailSeconds))
            {
                RuleLog.Every("ServerChoice.Allows", RuleLog.DetailSeconds, $"ServerChoice.Allows: returns {allowed}");
            }

            return allowed;
        }
    }
}
