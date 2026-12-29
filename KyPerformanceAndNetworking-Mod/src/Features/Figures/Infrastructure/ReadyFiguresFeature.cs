// ReadyFiguresFeature.cs - Far figures are drawn from ready poses (CRW-03). Off until it is proven.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Figures.Infrastructure;

/// <summary>Far figures are drawn from ready poses (CRW-03). Off until it is proven.</summary>
internal sealed class ReadyFiguresFeature : IFeature
{
    internal const string FeatureId = "ready-figures";
    private readonly FeatureGroup _group;

    internal ReadyFiguresFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.FarFiguresFromPoses, Poses);
        ModLog.Verbose($"ReadyFiguresFeature: made, id={Id}");
    }

    /// <summary>CRW-03: has a switch of its own.</summary>
    internal static FeatureUnit Poses { get; } = FeatureUnits.Make("CRW-03", ReadyFigures.Forget,
        new ListenerPart("ReadyFigures", () => FeatureBook.Listen(ReadyFigures.Round),
            () =>
            {
                FeatureBook.Quit(ReadyFigures.Round);
                ReadyFigures.Forget();
            }));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("ReadyFiguresFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("ReadyFiguresFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("ReadyFiguresFeature.Stop", _group.Stop());
    }
}
