// IRecordView.cs - What the send list of a player asks about records, as the pure code sees it (NET-06).

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>What the send list of a player asks about records, as the pure code sees it (NET-06).</summary>
/// <typeparam name="T">The game's object for one record.</typeparam>
internal interface IRecordView<T>
{
    /// <summary>Does the record still exist, and has the player an older state of it or none?</summary>
    bool Owes(T record);

    /// <summary>The zone it is in now.</summary>
    uint ZoneOf(T record);

    /// <summary>Is it seen from far away?</summary>
    bool IsSeenFromFar(T record);

    /// <summary>Its kind, and how early it goes among its kind: the lowest value first.</summary>
    (SendClass Kind, float Value) Rank(T record);

    /// <summary>The cell of 16 m it is in.</summary>
    (int East, int North) CellOf(T record);

    /// <summary>How far a cell is from the player, in cells.</summary>
    int Ring((int East, int North) cell);

    /// <summary>Must it not wait for its turn by distance? Ground, creatures, a new owner.</summary>
    bool GoesFirst(T record);

    /// <summary>Adds every record of a zone.</summary>
    void Walk(uint zone, List<T> all);
}
