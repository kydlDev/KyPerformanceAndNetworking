// SignTextsFeature.cs - The text of far signs is not drawn (REN-14). Off until its look is approved.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>The text of far signs is not drawn (REN-14). Off until its look is approved.</summary>
internal sealed class SignTextsFeature : IFeature
{
    internal const string FeatureId = "sign-texts";
    private readonly FeatureGroup _group;

    internal SignTextsFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.NoFarSignText, DrawingFeature.SignText);
        ModLog.Verbose($"SignTextsFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("SignTextsFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("SignTextsFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("SignTextsFeature.Stop", _group.Stop());
    }
}
