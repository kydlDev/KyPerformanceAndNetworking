// RecordLine.cs - One direction of a connection on which only changes go (NET-09).

using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     One direction of a connection on which only changes go (NET-09). When the receiving side cannot read a message,
///     it asks once for a new start; everything until then is passed over, and the sending side sends those records
///     again.
/// </summary>
internal sealed class RecordLine
{
    internal RecordMemory Memory { get; } = new();

    /// <summary>The number of the current start, 0 to 255.</summary>
    internal byte Start { get; private set; }

    /// <summary>The receiving side could not read something since the last start.</summary>
    internal bool Broken { get; private set; }

    /// <summary>Receiving: a message of this start arrived. Expected outcome: true when it may be read.</summary>
    internal bool Follow(byte start)
    {
        if (start != Start)
        {
            Start = start;
            Broken = false;
            Memory.Clear();
        }

        if (RuleLog.Due("RecordLine.Follow", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordLine.Follow", RuleLog.DetailSeconds, $"RecordLine.Follow: start {start}, " +
                $"broken={Broken}");
        }

        return !Broken;
    }

    /// <summary>Receiving: a message could not be read.</summary>
    internal void Break()
    {
        RuleLog.Verbose($"RecordLine.Break: start {Start}");
        Broken = true;
        Memory.Clear();
    }

    /// <summary>Sending: the other side asks for a new start. Expected outcome: false for an old request.</summary>
    internal bool Restart(byte asked)
    {
        bool fits = asked == Start;
        if (fits)
        {
            Start = unchecked((byte)(Start + 1));
            Memory.Clear();
        }

        RuleLog.Verbose($"RecordLine.Restart: asked for {asked}, returns {fits}");
        return fits;
    }
}
