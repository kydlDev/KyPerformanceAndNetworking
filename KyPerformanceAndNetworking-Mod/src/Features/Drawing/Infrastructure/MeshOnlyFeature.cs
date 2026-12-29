// MeshOnlyFeature.cs - Far pieces stay a mesh only, where that is allowed (REN-17). Off until it is proven.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Far pieces stay a mesh only, where that is allowed (REN-17). Off until it is proven.</summary>
internal sealed class MeshOnlyFeature : IFeature
{
    internal const string FeatureId = "mesh-only";
    private readonly FeatureGroup _group;

    internal MeshOnlyFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.FarPiecesAsMeshes, Meshes);
        ModLog.Verbose($"MeshOnlyFeature: made, id={Id}");
    }

    /// <summary>REN-17: has a switch of its own.</summary>
    internal static FeatureUnit Meshes { get; } = FeatureUnits.Make("REN-17", MeshSwitch.Forget,
        new ListenerPart("MeshSwitch", () =>
        {
            MeshSwitch.Begin();
            FeatureBook.Listen(MeshSwitch.Round);
        }, () =>
        {
            FeatureBook.Quit(MeshSwitch.Round);
            MeshSwitch.End();
        }));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("MeshOnlyFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("MeshOnlyFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("MeshOnlyFeature.Stop", _group.Stop());
    }
}
