// IPost.cs - What the delivery of messages needs to know and to do, as the pure code sees it (OWN-06).

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>What the delivery of messages needs to know and to do, as the pure code sees it (OWN-06).</summary>
/// <typeparam name="T">The game's message.</typeparam>
/// <typeparam name="TKey">The game's ID of an object.</typeparam>
internal interface IPost<T, TKey>
{
    /// <summary>This PC.</summary>
    long Self { get; }

    /// <summary>Is this PC the server, which knows every owner first?</summary>
    bool IsServer { get; }

    /// <summary>Can the server deliver messages itself, because it has this mod?</summary>
    bool ServerDelivers { get; }

    /// <summary>Who takes care of the object, as far as this PC knows; 0 = nobody.</summary>
    long OwnerOf(TKey about);

    /// <summary>Is the object really there on this PC, not only its record?</summary>
    bool IsHere(TKey about);

    /// <summary>Server only: does the owner know by now that he is it?</summary>
    bool OwnerKnows(TKey about, long owner);

    /// <summary>Server only: tells the owner as soon as possible.</summary>
    void TellOwner(TKey about, long owner);

    /// <summary>Server only: nobody takes care of the object; looks for somebody now, by the game's own rule.</summary>
    void FindOwner(TKey about);

    /// <summary>Lets the game act on the message on this PC.</summary>
    void Apply(Letter<T, TKey> letter);

    /// <summary>Sends the message to another PC, through the server.</summary>
    void Send(Letter<T, TKey> letter, long target);

    /// <summary>Nobody could act on it in time. This is the only copy of the message.</summary>
    void GiveUp(Letter<T, TKey> letter);
}
