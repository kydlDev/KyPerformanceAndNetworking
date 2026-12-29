// SimplerModelsFeature.cs - Things without a far version get two simpler models (REN-33). Off until it is proven.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Things without a far version get two simpler models (REN-33). Off until it is proven.</summary>
internal sealed class SimplerModelsFeature : IFeature
{
    internal const string FeatureId = "simpler-models";
    private readonly FeatureGroup _group;

    internal SimplerModelsFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.SimplerModelsFromAfar, Far);
        ModLog.Verbose($"SimplerModelsFeature: made, id={Id}");
    }

    /// <summary>REN-33: has a switch of its own.</summary>
    internal static FeatureUnit Far { get; } = FeatureUnits.Make("REN-33", SimplerModels.Forget,
        new ListenerPart("SimplerModels", () => FeatureBook.Listen(SimplerModels.Round),
            () =>
            {
                FeatureBook.Quit(SimplerModels.Round);
                SimplerModels.Forget();
            }));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("SimplerModelsFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("SimplerModelsFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("SimplerModelsFeature.Stop", _group.Stop());
    }
}
