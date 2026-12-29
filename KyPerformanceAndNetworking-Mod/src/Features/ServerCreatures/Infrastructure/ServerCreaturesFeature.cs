// ServerCreaturesFeature.cs - A dedicated server runs calm wild creatures (OWN-13 to OWN-17). Off by default.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.ServerCreatures.Infrastructure;

/// <summary>
///     A dedicated server runs calm wild creatures (OWN-13 to OWN-17). Off by default. Players do not have to be told
///     about it: only the server gives things to somebody, so nobody takes a creature back by himself.
/// </summary>
internal sealed class ServerCreaturesFeature : IFeature
{
    internal const string FeatureId = "server-creatures";
    private readonly FeatureGroup _group;

    internal ServerCreaturesFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.ServerRunsCreatures, Runs);
        ModLog.Verbose($"ServerCreaturesFeature: made, id={Id}");
    }

    /// <summary>OWN-13 to OWN-17: has a switch of its own.</summary>
    internal static FeatureUnit Runs { get; } = FeatureUnits.Make("OWN-13", ServerRounds.Forget,
        new ListenerPart("ServerRounds", () =>
        {
            ServerRounds.Begin();
            FeatureBook.Listen(ServerRounds.Round);
        }, () =>
        {
            FeatureBook.Quit(ServerRounds.Round);
            ServerRounds.End();
        }),
        new HarmonyPatchPart("OWN-13", typeof(ServerRunsPatch), "a server cannot run a creature far from its own place",
            "ZDOMan.IsInPeerActiveArea"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("ServerCreaturesFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("ServerCreaturesFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("ServerCreaturesFeature.Stop", _group.Stop());
    }
}
