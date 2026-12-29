// KeptBlocksFeature.cs - Joined blocks of buildings stay on the disk (REN-15). Off until it is proven to be faster.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Joined blocks of buildings stay on the disk (REN-15). Off until it is proven to be faster.</summary>
internal sealed class KeptBlocksFeature : IFeature
{
    internal const string FeatureId = "kept-blocks";
    private readonly FeatureGroup _group;

    internal KeptBlocksFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.KeepBlocksOnDisk, Kept);
        ModLog.Verbose($"KeptBlocksFeature: made, id={Id}");
    }

    /// <summary>REN-15: works inside the blocks of REN-02; has a switch of its own.</summary>
    internal static FeatureUnit Kept { get; } = FeatureUnits.Make("REN-15", KeptBlocks.Forget,
        new ListenerPart("KeptBlocks", KeptBlocks.Begin, KeptBlocks.End));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("KeptBlocksFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("KeptBlocksFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("KeptBlocksFeature.Stop", _group.Stop());
    }
}
