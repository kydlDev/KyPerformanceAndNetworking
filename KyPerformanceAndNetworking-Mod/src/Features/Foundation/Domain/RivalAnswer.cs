// RivalAnswer.cs - What happens when another mod replaces the same game method (FND-05).

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>What happens when another mod replaces the same game method (FND-05).</summary>
internal enum RivalAnswer
{
    /// <summary>Ours works, and the other mod's part stays where it is.</summary>
    BothStay,

    /// <summary>Ours works, and the other mod's part is taken out until ours is off again.</summary>
    TheOtherMoves,

    /// <summary>Our feature is off in this world.</summary>
    WeMakeRoom
}
