// EasyGuessesFeature.cs - Places that others would guess right are not sent (NET-35). Off by default.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Motion.Infrastructure;

/// <summary>Places that others would guess right are not sent (NET-35). Off by default.</summary>
internal sealed class EasyGuessesFeature : IFeature
{
    internal const string FeatureId = "easy-guesses";
    private readonly FeatureGroup _group;

    internal EasyGuessesFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.SkipEasyGuesses, Guesses);
        ModLog.Verbose($"EasyGuessesFeature: made, id={Id}");
    }

    /// <summary>NET-35: has a switch of its own.</summary>
    internal static FeatureUnit Guesses { get; } = FeatureUnits.Make("NET-35", () => { },
        new ListenerPart("EasyGuesses", () => EasyGuesses.Switch(true), () => EasyGuesses.Switch(false)));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("EasyGuessesFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("EasyGuessesFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("EasyGuessesFeature.Stop", _group.Stop());
    }
}
