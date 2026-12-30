// FixesFeature.cs - Repairs faults of the game that other features do not cover (FIX).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

/// <summary>
///     Repairs faults of the game that other features do not cover (FIX; each unit below names its fault).
/// </summary>
internal sealed class FixesFeature : IFeature
{
    internal const string FeatureId = "fixes";
    private readonly FeatureGroup _group;

    internal FixesFeature()
    {
        WorldFixes.Effects.EnterWorld = MissingEntries.Clean;
        WorldFixes.Fonts.EnterWorld = SpareFonts.Share;
        _group = new FeatureGroup(FeatureId, () => ModSettings.GameBugFixes, CreatureFixes.Health,
            CreatureFixes.Breeding, CreatureFixes.Night, WorldFixes.Feasts, WorldFixes.Floors, CreatureFixes.Water,
            CreatureFixes.Warmth, CreatureFixes.Tails, WorldFixes.Growth, WorldFixes.Effects, WorldFixes.Zones,
            WorldFixes.Sounds, CreatureFixes.Ice, WorldFixes.Chests, WorldFixes.Contents,
            WorldFixes.PathRoom, WorldFixes.Doubles,
            WorldFixes.Lines, CreatureFixes.Boats, CreatureFixes.Sinking, WorldFixes.Fonts);
        ModLog.Verbose($"FixesFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("FixesFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("FixesFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("FixesFeature.Stop", _group.Stop());
    }
}
