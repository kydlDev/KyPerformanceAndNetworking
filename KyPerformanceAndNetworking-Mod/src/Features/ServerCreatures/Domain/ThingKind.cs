// ThingKind.cs - What a thing is good for when the server runs a creature near it (OWN-13).

namespace KyPerformanceAndNetworking.Features.ServerCreatures.Domain;

/// <summary>What a thing is good for when the server runs a creature near it (OWN-13).</summary>
internal enum ThingKind
{
    /// <summary>Decoration, items, effects: the server does not make it.</summary>
    Nothing,

    /// <summary>A change of the ground.</summary>
    Land,

    /// <summary>Something a creature can bump into or stand on.</summary>
    Obstacle,

    /// <summary>A wild creature that the server may run.</summary>
    Creature,

    /// <summary>A living thing that somebody else runs: players, tames, bosses.</summary>
    Being
}
