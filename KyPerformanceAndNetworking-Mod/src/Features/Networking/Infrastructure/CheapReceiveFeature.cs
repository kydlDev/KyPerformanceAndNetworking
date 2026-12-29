// CheapReceiveFeature.cs - Messages that come in cost less time (NET-20). Off by default.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>Messages that come in cost less time (NET-20). Off by default.</summary>
internal sealed class CheapReceiveFeature : IFeature
{
    internal const string FeatureId = "cheap-receive";
    private readonly FeatureGroup _group;

    internal CheapReceiveFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.CheaperReceiving, DirectCalls.Unit, SteamPost.Share);
        ModLog.Verbose($"CheapReceiveFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("CheapReceiveFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("CheapReceiveFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("CheapReceiveFeature.Stop", _group.Stop());
    }
}
