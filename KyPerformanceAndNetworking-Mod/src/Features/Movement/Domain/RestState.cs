// RestState.cs - Does a thing that somebody else takes care of stand still? (SIM-06)

namespace KyPerformanceAndNetworking.Features.Movement.Domain;

/// <summary>
///     Does a thing that somebody else takes care of stand still (SIM-06)? It does when the game's own step changed
///     nothing and can change nothing as long as its record stays the same.
/// </summary>
internal sealed class RestState
{
    /// <summary>The game goes on calculating with the last speed for so long after a message.</summary>
    internal const float GuessSeconds = 2f;

    private uint _data;
    private int _frame = -1;
    private uint _owner;
    private (float X, float Y, float Z) _place;
    private bool _still;
    private (float X, float Y, float Z, float W) _turn;

    /// <summary>
    ///     The quick question before <see cref="IsStill" />. Expected outcome: false when it moves or has news.
    /// </summary>
    internal bool MayBeStill(uint data, uint owner)
    {
        return RuleLog.Decision("RestState.MayBeStill", _still && _data == data && _owner == owner);
    }

    /// <summary>Expected outcome: true when the game's step would do nothing.</summary>
    internal bool IsStill(uint data, uint owner, (float X, float Y, float Z) place,
        (float X, float Y, float Z, float W) turn)
    {
        bool untouched = _still && _data == data && _owner == owner;
        bool still = untouched && _place.Equals(place) && _turn.Equals(turn);
        return RuleLog.Decision("RestState.IsStill", still);
    }

    /// <summary>The game has just moved it, or not.</summary>
    /// <param name="data">The number of the record's content.</param>
    /// <param name="owner">The number of its owner's change.</param>
    /// <param name="place">Where it is now.</param>
    /// <param name="turn">How it is turned now.</param>
    /// <param name="frame">
    ///     The number of the frame. The game moves a thing once in a frame, so a second step in it proves nothing.
    /// </param>
    /// <param name="done">Is there nothing left to calculate: no speed to go on with, nothing it hangs on?</param>
    internal void Note(uint data, uint owner, (float X, float Y, float Z) place,
        (float X, float Y, float Z, float W) turn, int frame, bool done)
    {
        bool nothingNew = _data == data && _owner == owner && _place.Equals(place) && _turn.Equals(turn);
        _still = nothingNew && (_frame == frame ? _still : done);
        _frame = frame;
        _data = data;
        _owner = owner;
        _place = place;
        _turn = turn;
        if (RuleLog.Due("RestState.Note", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RestState.Note", RuleLog.DetailSeconds, $"RestState.Note: record {data}/{owner}, " +
                                                                   $"done={done}, still={_still}");
        }
    }
}
