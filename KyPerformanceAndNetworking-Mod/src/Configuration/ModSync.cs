// ModSync.cs - Which versions of players and server play together, and the settings the server decides.

using KydlCore.Common;
using KydlCore.ServerSync;
using KyPerformanceAndNetworking.Bootstrap;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Configuration;

/// <summary>
///     Which versions of players and server play together, and the settings the server decides (KydlCore's KyNetwork).
///     ClientOnly: a player or a server without this mod is never refused (NET-22). One setting:
///     KyNetwork.Share(ModSync.Sync, entry); every setting tagged IsAdminOnly is shared in Plugin.Awake.
/// </summary>
internal static class ModSync
{
    /// <summary>The mod's own connection to KydlCore's version check and server settings.</summary>
    internal static readonly ConfigSync Sync = Make();

    // KydlCore asks for equal versions; here the same first number is enough (D-030)
    private static ConfigSync Make()
    {
        ConfigSync sync = KyNetwork.Register(Plugin.ModGuid, Plugin.ModName, Plugin.ModVersion,
            KyNetworkLevel.ClientOnly);
        sync.MinimumRequiredVersion = VersionRange.Oldest(Plugin.ModVersion);
        ModLog.Verbose($"ModSync.Make: {Plugin.ModVersion}, plays with {sync.MinimumRequiredVersion} and newer");
        return sync;
    }
}
