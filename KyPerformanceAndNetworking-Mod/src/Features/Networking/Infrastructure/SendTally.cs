// SendTally.cs - What limits the sending of a large base? One line in the log for every 15 seconds of it (NET-39).

using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     What limits the sending of a large base (NET-39)? One line in the log for every 15 seconds in which more was
///     waiting than went out. It tells whether the time of the frame, the line or the number of packets was used up.
/// </summary>
internal static class SendTally
{
    private const float LineSeconds = 15f;
    private const double BytesPerKilobyte = 1024d;

    private static float _from;
    private static int _turns;
    private static int _open;
    private static int _late;
    private static int _passes;
    private static double _milliseconds;
    private static double _records;
    private static double _packed;

    /// <summary>Bytes of records since the start of the game, before packing.</summary>
    internal static long EverBytes { get; private set; }

    /// <summary>One packet went out.</summary>
    /// <param name="records">Its size before packing, in bytes.</param>
    /// <param name="packed">What is on its way because of it, in bytes.</param>
    internal static void Pass(int records, int packed)
    {
        _passes++;
        EverBytes += records;
        _records += records;
        _packed += packed;
        if (RuleLog.Due("SendTally.Pass", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendTally.Pass", RuleLog.DetailSeconds, $"SendTally.Pass: {records} B as {packed} B");
        }
    }

    /// <summary>The turn of one player is over.</summary>
    /// <param name="milliseconds">So long it took.</param>
    /// <param name="more">Was more waiting?</param>
    /// <param name="late">Was the time of the frame used up?</param>
    /// <param name="window">Bytes that may be on their way to him.</param>
    internal static void Turn(double milliseconds, bool more, bool late, int window)
    {
        _turns++;
        _open += more ? 1 : 0;
        _late += more && late ? 1 : 0;
        _milliseconds += milliseconds;
        float passed = Time.realtimeSinceStartup - _from;
        if (passed >= LineSeconds)
        {
            if (_open > 0)
            {
                ModLog.Info($"Sending a large base, last {passed:0} s: {_turns} turns with {_passes} packets in " +
                            $"{_milliseconds:0} ms, {_records / BytesPerKilobyte / passed:0} KB/s of records as " +
                            $"{_packed / BytesPerKilobyte / passed:0} KB/s; more was waiting after {_open} turns, " +
                            $"{_late} of them ended because of the time; window {window / BytesPerKilobyte:0} KB");
            }

            Forget();
        }

        if (RuleLog.Due("SendTally.Turn", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendTally.Turn", RuleLog.DetailSeconds, $"SendTally.Turn: {milliseconds:0.0} ms, " +
                                                                   $"more={more}, late={late}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"SendTally.Forget: {_turns} turn(s), {_passes} packet(s)");
        _from = Time.realtimeSinceStartup;
        _turns = 0;
        _open = 0;
        _late = 0;
        _passes = 0;
        _milliseconds = 0d;
        _records = 0d;
        _packed = 0d;
    }
}
