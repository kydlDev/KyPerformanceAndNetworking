// CrossplayPacking.cs - A crossplay connection packs its messages without stopping the game (NET-15).

using System;
using System.Collections.Generic;
using System.Threading;
using HarmonyLib;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     A crossplay connection packs its messages without stopping the game (NET-15). The game has a thread for it, but
///     that thread keeps the lock while it packs, and the game waits for the same lock whenever it sends or looks for
///     finished messages. Here that thread only hands the messages on to one of ours, which packs without the lock. One
///     thread and one queue, so order and bytes are the same.
/// </summary>
internal static class CrossplayPacking
{
    private const int LongestWaitMs = 2000;
    private const int LookMs = 5;

    /// <summary>The lock of the game's thread.</summary>
    private static readonly object Door =
        AccessTools.Field(typeof(PlayFabZLibWorkQueue), "m_lock").GetValue(null);

    private static readonly AccessTools.FieldRef<PlayFabZLibWorkQueue, Queue<byte[]>> ToPack = Line("m_inCompress");
    private static readonly AccessTools.FieldRef<PlayFabZLibWorkQueue, Queue<byte[]>> Packed = Line("m_outCompress");
    private static readonly AccessTools.FieldRef<PlayFabZLibWorkQueue, Queue<byte[]>> ToUnpack = Line("m_inDecompress");

    private static readonly AccessTools.FieldRef<PlayFabZLibWorkQueue, Queue<byte[]>> Unpacked = Line("m_outDecompres" +
        "s");

    private static readonly Func<PlayFabZLibWorkQueue, byte[], byte[]> Pack = Method("CompressOnThisThread");
    private static readonly Func<PlayFabZLibWorkQueue, byte[], byte[]> Unpack = Method("UncompressOnThisThread");

    private static readonly Queue<(PlayFabZLibWorkQueue Connection, bool Packs, byte[] Message)> Jobs = new();
    private static Thread _thread;
    private static bool _works;
    private static int _open;
    private static volatile bool _ending;

    internal static void Begin()
    {
        lock (Door)
        {
            _ending = false;
            _works = true;
        }

        ModLog.Verbose($"CrossplayPacking.Begin: works={_works}");
    }

    /// <summary>
    ///     Switched off: while the game's thread is locked out, everything that was handed on is finished, so nothing
    ///     newer can overtake it.
    /// </summary>
    internal static void End()
    {
        lock (Door)
        {
            _ending = true;
            int until = Environment.TickCount + LongestWaitMs;
            while (Volatile.Read(ref _open) > 0 && Environment.TickCount - until < 0)
            {
                Thread.Sleep(1);
            }

            _works = false;
        }

        ModLog.Verbose($"CrossplayPacking.End: {_open} message(s) left");
    }

    /// <summary>
    ///     On the game's thread, which holds the lock. Expected outcome: true when the messages of this connection were
    ///     handed on.
    /// </summary>
    internal static bool TryTake(PlayFabZLibWorkQueue connection)
    {
        bool takes = _works;
        if (takes)
        {
            HandOn(connection, false, ToUnpack(connection));
            HandOn(connection, true, ToPack(connection));
        }

        if (RuleLog.Due("CrossplayPacking.TryTake", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CrossplayPacking.TryTake", RuleLog.DetailSeconds, $"CrossplayPacking.TryTake: {_open} " +
                                                                             $"message(s) open, returns {takes}");
        }

        return takes;
    }

    private static void HandOn(PlayFabZLibWorkQueue connection, bool packs, Queue<byte[]> messages)
    {
        lock (Jobs)
        {
            while (messages.Count > 0)
            {
                Jobs.Enqueue((connection, packs, messages.Dequeue()));
                Interlocked.Increment(ref _open);
            }

            if (_thread == null)
            {
                _thread = new Thread(Work) { Name = "KyPAN crossplay", IsBackground = true };
                _thread.Start();
            }

            Monitor.Pulse(Jobs);
        }

        if (RuleLog.Due("CrossplayPacking.HandOn", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CrossplayPacking.HandOn", RuleLog.DetailSeconds, $"CrossplayPacking.HandOn: " +
                                                                            $"packs={packs}, {_open} message(s) open");
        }
    }

    // a background thread: it ends with the game
    private static void Work()
    {
        ModLog.Verbose($"CrossplayPacking.Work: begins, {_open} message(s) open");
        while (_thread != null)
        {
            (PlayFabZLibWorkQueue Connection, bool Packs, byte[] Message) job;
            lock (Jobs)
            {
                while (Jobs.Count == 0)
                {
                    Monitor.Wait(Jobs);
                }

                job = Jobs.Dequeue();
            }

            byte[] done = Change(job.Connection, job.Message, job.Packs ? Pack : Unpack);
            if (done != null)
            {
                PutBack(job.Packs ? Packed(job.Connection) : Unpacked(job.Connection), done);
            }

            Interlocked.Decrement(ref _open);
        }
    }

    // at the end the lock is held by the one who waits for us, so it is ours without asking
    private static void PutBack(Queue<byte[]> line, byte[] done)
    {
        bool held = false;
        while (!held && !_ending)
        {
            held = Monitor.TryEnter(Door, LookMs);
        }

        try
        {
            line.Enqueue(done);
        }
        finally
        {
            if (held)
            {
                Monitor.Exit(Door);
            }
        }

        if (RuleLog.Due("CrossplayPacking.PutBack", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CrossplayPacking.PutBack", RuleLog.DetailSeconds, $"CrossplayPacking.PutBack: " +
                                                                             $"{done.Length} bytes, held={held}");
        }
    }

    // the game drops a message it cannot unpack too
    private static byte[] Change(PlayFabZLibWorkQueue connection, byte[] message,
        Func<PlayFabZLibWorkQueue, byte[], byte[]> change)
    {
        byte[] done = null;
        try
        {
            done = change(connection, message);
        }
        catch (Exception ex)
        {
            ModLog.Verbose($"CrossplayPacking.Change: {message.Length} bytes - {ex.GetType().FullName}: {ex.Message}");
        }

        if (RuleLog.Due("CrossplayPacking.Change", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CrossplayPacking.Change", RuleLog.DetailSeconds, $"CrossplayPacking.Change: " +
                                                                            $"{message.Length} -> {done?.Length} " +
                                                                            $"bytes");
        }

        return done;
    }

    private static AccessTools.FieldRef<PlayFabZLibWorkQueue, Queue<byte[]>> Line(string field)
    {
        return AccessTools.FieldRefAccess<PlayFabZLibWorkQueue, Queue<byte[]>>(field);
    }

    private static Func<PlayFabZLibWorkQueue, byte[], byte[]> Method(string name)
    {
        if (RuleLog.Due("CrossplayPacking.Method", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CrossplayPacking.Method", RuleLog.DetailSeconds, $"CrossplayPacking.Method: method {name}");
        }

        return AccessTools.MethodDelegate<Func<PlayFabZLibWorkQueue, byte[], byte[]>>(
            AccessTools.Method(typeof(PlayFabZLibWorkQueue), name));
    }
}
