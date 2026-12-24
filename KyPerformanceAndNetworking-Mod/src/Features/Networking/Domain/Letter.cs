// Letter.cs - One message for the owner of an object, while it is on its way (OWN-06).

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>One message for the owner of an object, while it is on its way (OWN-06).</summary>
/// <typeparam name="T">The game's message.</typeparam>
/// <typeparam name="TKey">The game's ID of an object.</typeparam>
internal sealed class Letter<T, TKey>
{
    /// <summary>The game's message.</summary>
    internal T Content { get; set; }

    /// <summary>The message's own number, the same on every PC.</summary>
    internal long Id { get; set; }

    /// <summary>The object it is about.</summary>
    internal TKey About { get; set; }

    /// <summary>Seconds it may wait.</summary>
    internal double Patience { get; set; }

    /// <summary>When it started to wait on this PC.</summary>
    internal double Since { get; set; }

    /// <summary>Did it come to this PC as the owner's? Then somebody else may be meant by now.</summary>
    internal bool CameToMe { get; set; }

    /// <summary>Was it sent to everybody, because nobody was the owner? Then only the owner may act on it.</summary>
    internal bool CameToAll { get; set; }
}
