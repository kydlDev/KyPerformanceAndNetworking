// CardCopiesFeature.cs - The graphics card itself chooses which copies are in view (REN-22b). Off until it is proven.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>The graphics card itself chooses which copies are in view (REN-22b). Off until it is proven.</summary>
internal sealed class CardCopiesFeature : IFeature
{
    internal const string FeatureId = "card-copies";
    private readonly FeatureGroup _group;

    internal CardCopiesFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.CardChoosesPieces, Card);
        ModLog.Verbose($"CardCopiesFeature: made, id={Id}");
    }

    /// <summary>REN-22b: has a switch of its own.</summary>
    internal static FeatureUnit Card { get; } = FeatureUnits.Make("REN-22b", CardCopies.Forget,
        new ListenerPart("CardCopies", CardCopies.Begin, CardCopies.End));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("CardCopiesFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("CardCopiesFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("CardCopiesFeature.Stop", _group.Stop());
    }
}
