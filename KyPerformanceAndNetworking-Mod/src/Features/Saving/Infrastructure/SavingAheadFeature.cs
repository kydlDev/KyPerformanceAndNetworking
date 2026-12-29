// SavingAheadFeature.cs - The automatic world save is prepared ahead (SAV-02). Off until it is proven.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Saving.Infrastructure;

/// <summary>The automatic world save is prepared ahead (SAV-02). Off until it is proven.</summary>
internal sealed class SavingAheadFeature : IFeature
{
    internal const string FeatureId = "save-ahead";
    private readonly FeatureGroup _group;

    internal SavingAheadFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.SaveAhead, Ahead);
        ModLog.Verbose($"SavingAheadFeature: made, id={Id}");
    }

    /// <summary>SAV-02: works inside the copy of SAV-01.</summary>
    internal static FeatureUnit Ahead { get; } = FeatureUnits.Make("SAV-02", SaveAhead.Forget,
        new SaveFormatPart(),
        new ListenerPart("SaveAhead", () => FeatureBook.Listen(SaveAhead.Round),
            () => FeatureBook.Quit(SaveAhead.Round)));

    internal static bool IsOn => LifecycleRules.IsAttached(Ahead.State);

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("SavingAheadFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("SavingAheadFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("SavingAheadFeature.Stop", _group.Stop());
    }
}
