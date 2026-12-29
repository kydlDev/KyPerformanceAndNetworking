// NetworkingFeature.cs - What is sent to whom, how fast, and who takes care of what (NET, OWN).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.ServerCreatures.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>What is sent to whom, how fast, and who takes care of what (NET, OWN).</summary>
internal sealed class NetworkingFeature : IFeature
{
    internal const string FeatureId = "networking";
    private readonly FeatureGroup _group;

    internal NetworkingFeature()
    {
        ConnectionUnits.Agreements.EnterWorld = Talk.Begin;
        Talk.Offer(ServerEdits.Ability, () => LifecycleRules.IsAttached(RecordUnits.Edits.State), ServerEdits.Take);
        Talk.Offer(PackedRecords.Ability, () => LifecycleRules.IsAttached(SendingUnits.Packed.State),
            PackedRecords.Take);
        Talk.Offer(ChangedRecords.Ability, () => LifecycleRules.IsAttached(SendingUnits.Changed.State),
            ChangedRecords.Take);
        Talk.AlwaysTake(PackedRecords.Ability);
        Talk.AlwaysTake(ChangedRecords.Ability);
        Talk.Offer(ServerWord.Ability, () => LifecycleRules.IsAttached(ServerWord.Told.State), ServerWord.Take);
        Talk.Offer(MapMarkers.Ability, () => LifecycleRules.IsAttached(PlaceUnits.Markers.State), MapMarkers.Take);
        _group = new FeatureGroup(FeatureId, () => ModSettings.SmootherMultiplayer, ConnectionUnits.Agreements,
            SendingUnits.Sending, SendingUnits.List, SendingUnits.OwnChanges, SendingUnits.Order, SendingUnits.Window,
            SendingUnits.Upload, SendingUnits.Encoding, RecordUnits.Movers, RecordUnits.Fires, RecordUnits.Ground,
            OwnerUnits.Delivery, OwnerUnits.Hits, OwnerUnits.Stations, ConnectionUnits.Joining,
            ConnectionUnits.Broadcast, ConnectionUnits.Destroyed, RecordUnits.Tilts,
            RecordUnits.FarAnimals, RecordUnits.IdleSounds, RecordUnits.Unseen,
            OwnerUnits.Ownership, OwnerUnits.Leaving,
            PlaceUnits.Passengers,
            RecordUnits.Edits, OwnerUnits.OldNews, ConnectionUnits.Clock, ConnectionUnits.Doors, ConnectionUnits.Leave,
            OwnerUnits.Belongings, OwnerUnits.Pickup, PlaceUnits.Markers, SendingUnits.Packed, SendingUnits.Changed,
            PlaceUnits.Stamps, ConnectionUnits.Crossplay, ConnectionUnits.Leavers, PlaceUnits.Place,
            PlaceUnits.OpenOnes, RecordUnits.Blocks, RecordUnits.Insides, RecordUnits.Kinds,
            ConnectionUnits.SteamJoins, ServerWord.Told);
        ModLog.Verbose($"NetworkingFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("NetworkingFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("NetworkingFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("NetworkingFeature.Stop", _group.Stop());
    }
}
