// EqualPiecesFeature.cs - Heavy equal pieces are drawn as copies by the graphics card (REN-22). Off until it is proven.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Heavy equal pieces are drawn as copies by the graphics card (REN-22). Off until it is proven.</summary>
internal sealed class EqualPiecesFeature : IFeature
{
    internal const string FeatureId = "equal-pieces";
    private readonly FeatureGroup _group;

    internal EqualPiecesFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.DrawEqualPiecesTogether, Copies);
        ModLog.Verbose($"EqualPiecesFeature: made, id={Id}");
    }

    /// <summary>REN-22: has a switch of its own.</summary>
    internal static FeatureUnit Copies { get; } = FeatureUnits.Make("REN-22", EqualPieces.Forget,
        new ListenerPart("EqualPieces", () =>
        {
            EqualPieces.Begin();
            FeatureBook.Listen(EqualPieces.Round);
        }, () =>
        {
            FeatureBook.Quit(EqualPieces.Round);
            EqualPieces.End();
        }));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("EqualPiecesFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("EqualPiecesFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("EqualPiecesFeature.Stop", _group.Stop());
    }
}
