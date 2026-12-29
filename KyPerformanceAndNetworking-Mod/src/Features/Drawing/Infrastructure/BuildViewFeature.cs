// BuildViewFeature.cs - While the player builds, the blocks around him show their single pieces (REN-16). Off until it
// is proven.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     While the player builds, the blocks around him show their single pieces (REN-16). Off until it is proven.
/// </summary>
internal sealed class BuildViewFeature : IFeature
{
    internal const string FeatureId = "build-view";
    private readonly FeatureGroup _group;

    internal BuildViewFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.SinglePiecesWhileBuilding, Tool);
        ModLog.Verbose($"BuildViewFeature: made, id={Id}");
    }

    /// <summary>REN-16: has a switch of its own.</summary>
    internal static FeatureUnit Tool { get; } = FeatureUnits.Make("REN-16", ToolInHand.Forget,
        new ListenerPart("ToolInHand", () => FeatureBook.Listen(ToolInHand.Round),
            () =>
            {
                FeatureBook.Quit(ToolInHand.Round);
                ToolInHand.Forget();
            }));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("BuildViewFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("BuildViewFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("BuildViewFeature.Stop", _group.Stop());
    }
}
