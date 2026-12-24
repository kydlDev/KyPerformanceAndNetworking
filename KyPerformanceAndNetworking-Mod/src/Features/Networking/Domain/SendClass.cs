// SendClass.cs - What kind of thing a record belongs to, the most urgent first (NET-05).

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>What kind of thing a record belongs to, the most urgent first (NET-05).</summary>
internal enum SendClass
{
    /// <summary>Somebody else takes care of it now, or a player or creature that just appeared.</summary>
    Urgent,

    /// <summary>A creature that has a target.</summary>
    Fight,

    /// <summary>Other players, creatures, projectiles, ships and carts.</summary>
    Actor,

    /// <summary>Doors, chests, stations, items on the ground.</summary>
    Interactive,

    /// <summary>Building pieces and changed ground.</summary>
    World,

    /// <summary>Trees, rocks, and everything that is only seen from far away.</summary>
    Scenery,

    /// <summary>Anything that has waited longer than its kind may, see <see cref="SendLimits" />.</summary>
    Late
}
