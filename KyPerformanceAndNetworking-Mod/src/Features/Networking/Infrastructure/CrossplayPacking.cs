// CrossplayPacking.cs - A crossplay connection packs its messages without stopping the game (NET-15).

using System;
using System.Collections.Generic;
using System.Threading;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     A crossplay connection packs its messages without stopping the game (NET-15). The game has a thread for it, but
///     that thread keeps the lock while it packs, and the game waits for the same lock whenever it sends or looks for
///     finished messages. Here the lock is only held while messages are taken out and put back. Order and bytes are the
///     same.
/// </summary>
internal static class CrossplayPacking
{
    private static readonly AccessTools.FieldRef<PlayFabZLibWorkQueue, Queue<byte[]>> ToPack = Queue("m_inCompress");
    private static readonly AccessTools.FieldRef<PlayFabZLibWorkQueue, Queue<byte[]>> Packed = Queue("m_outCompress");

    private static readonly AccessTools.FieldRef<PlayFabZLibWorkQueue, Queue<byte[]>> ToUnpack =
        Queue("m_inDecompress");

    private static readonly AccessTools.FieldRef<PlayFabZLibWorkQueue, Queue<byte[]>> Unpacked =
        Queue("m_outDecompress");

    private static readonly Func<PlayFabZLibWorkQueue, byte[], byte[]> Pack = Method("CompressOnThisThread");
    private static readonly Func<PlayFabZLibWorkQueue, byte[], byte[]> Unpack = Method("UncompressOnThisThread");

    /// <summary>
    ///     The work of the game's thread. Expected outcome: it only returns after the feature was switched off; the
    ///     game's own loop goes on then.
    /// </summary>
    internal static void Work(ManualResetEventSlim work, object door, List<PlayFabZLibWorkQueue> connections)
    {
        ModLog.Verbose($"CrossplayPacking.Work: begins, {connections.Count} connection(s)");
        while (LifecycleRules.IsAttached(NetworkingFeature.Crossplay.State))
        {
            work.Wait();
            work.Reset();
            PlayFabZLibWorkQueue[] now;
            lock (door)
            {
                now = connections.ToArray();
            }

            foreach (PlayFabZLibWorkQueue connection in now)
            {
                Do(connection, door, ToUnpack(connection), Unpacked(connection), Unpack);
                Do(connection, door, ToPack(connection), Packed(connection), Pack);
            }
        }

        // what came in at the last moment is for the game's own loop
        work.Set();
        ModLog.Verbose($"CrossplayPacking.Work: ends, state {NetworkingFeature.Crossplay.State}");
    }

    private static void Do(PlayFabZLibWorkQueue connection, object door, Queue<byte[]> from, Queue<byte[]> to,
        Func<PlayFabZLibWorkQueue, byte[], byte[]> change)
    {
        byte[][] messages;
        lock (door)
        {
            messages = from.ToArray();
            from.Clear();
        }

        foreach (byte[] message in messages)
        {
            byte[] done = Change(connection, message, change);
            if (done != null)
            {
                lock (door)
                {
                    to.Enqueue(done);
                }
            }
        }

        if (RuleLog.Due("CrossplayPacking.Do", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CrossplayPacking.Do", RuleLog.DetailSeconds, $"CrossplayPacking.Do: {messages.Length} " +
                $"message(s)");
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
                $"{message.Length} -> {done?.Length} bytes");
        }

        return done;
    }

    private static AccessTools.FieldRef<PlayFabZLibWorkQueue, Queue<byte[]>> Queue(string field) =>
        AccessTools.FieldRefAccess<PlayFabZLibWorkQueue, Queue<byte[]>>(field);

    private static Func<PlayFabZLibWorkQueue, byte[], byte[]> Method(string name) =>
        AccessTools.MethodDelegate<Func<PlayFabZLibWorkQueue, byte[], byte[]>>(
            AccessTools.Method(typeof(PlayFabZLibWorkQueue), name));
}
