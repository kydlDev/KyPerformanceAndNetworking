// CreatureOwnersFeature.cs - The best player runs each creature (OWN-01, 03, 04, 05, 09, 10). Off by default.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Features.CreatureOwners.Infrastructure;

/// <summary>The best player runs each creature (OWN-01, 03, 04, 05, 09, 10). Off by default.</summary>
internal sealed class CreatureOwnersFeature : IFeature
{
    internal const string FeatureId = "creature-owners";
    private readonly FeatureGroup _group;

    internal CreatureOwnersFeature()
    {
        Talk.Offer(PcReports.Ability, () => LifecycleRules.IsAttached(Choice.State), PcReports.Take);
        Talk.Offer(HuntReports.Ability, () => LifecycleRules.IsAttached(Choice.State), HuntReports.Take);
        Talk.Offer(HandOver.Ability, () => LifecycleRules.IsAttached(Moves.State), HandOver.Take);
        _group = new FeatureGroup(FeatureId, () => ModSettings.BestPlayerRunsCreatures, Moves, Choice);
        ModLog.Verbose($"CreatureOwnersFeature: made, id={Id}");
    }

    /// <summary>OWN-01, 03, 09, 10: who is the best one?</summary>
    internal static FeatureUnit Choice { get; } = FeatureUnits.Make("OWN-01", () =>
        {
            OwnerChoice.Forget();
            PcReports.Forget();
            HuntReports.Forget();
            BadCompany.Forget();
        },
        new ListenerPart("OwnerChoice", () =>
        {
            FeatureBook.Listen(OwnerChoice.Round);
            FeatureBook.Listen(PcReports.Round);
            FeatureBook.Listen(HuntReports.Round);
            OwnershipPass.WentThrough += OwnerChoice.See;
            HandOver.Passed += OwnerChoice.Moved;
            Delivery.Seen += HuntReports.Passed;
        }, () =>
        {
            FeatureBook.Quit(OwnerChoice.Round);
            FeatureBook.Quit(PcReports.Round);
            FeatureBook.Quit(HuntReports.Round);
            OwnershipPass.WentThrough -= OwnerChoice.See;
            HandOver.Passed -= OwnerChoice.Moved;
            Delivery.Seen -= HuntReports.Passed;
        }));

    /// <summary>OWN-04, 05: the steps of a move.</summary>
    internal static FeatureUnit Moves { get; } = FeatureUnits.Make("OWN-04", HandOver.Forget,
        new ListenerPart("HandOver", () => FeatureBook.Listen(HandOver.Round),
            () => FeatureBook.Quit(HandOver.Round)));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("CreatureOwnersFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("CreatureOwnersFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("CreatureOwnersFeature.Stop", _group.Stop());
    }
}
