// MessageTestHooks.cs - the DrakesTestLab hooks that weigh the messages this PC sends, each kind by itself.

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks that weigh the messages this PC sends, each kind by itself, against everything it sends
///     (user, 2026-12-29: proof instead of estimates). Needs the part NET-14 and at least one other player.
/// </summary>
internal static class MessageTestHooks
{
    private const long Thousand = 1000L;

    private static readonly Dictionary<int, (long Calls, long Bytes, long Content)> Kinds = new();
    private static long _records;

    /// From now on every message is weighed.
    [TestHook("KyPerformanceAndNetworking.messagesBegin")]
    private static bool MessagesBegin()
    {
        Kinds.Clear();
        _records = SendTally.EverBytes;
        BroadcastPatch.Leaves = Weigh;
        return Kinds.Count == 0 && BroadcastPatch.Leaves != null;
    }

    /// How many messages of this name left since then.
    [TestHook("KyPerformanceAndNetworking.messagesSent")]
    private static int MessagesSent(string name)
    {
        return (int)Of(name).Calls;
    }

    /// How many bytes the content of these messages had, without the address: for "SetTrigger" the names of actions.
    [TestHook("KyPerformanceAndNetworking.messagesContent")]
    private static int MessagesContent(string name)
    {
        return (int)Of(name).Content;
    }

    /// The content of these messages in thousandths of everything that was sent, records included. Ends the weighing.
    [TestHook("KyPerformanceAndNetworking.messagesShare")]
    private static int MessagesShare(string name)
    {
        BroadcastPatch.Leaves = null;
        long records = SendTally.EverBytes - _records;
        long messages = Kinds.Values.Sum(one => one.Bytes);
        long all = records + messages;
        (long calls, long bytes, long content) = Of(name);
        int share = all == 0L ? -1 : (int)(Thousand * content / all);
        ModLog.Info($"MessageTestHooks.MessagesShare: {name}, {calls} message(s) of {bytes} B with {content} B " +
                    $"content; all messages {messages} B, records {records} B; returns {share} of 1000");
        return share;
    }

    private static (long Calls, long Bytes, long Content) Of(string name)
    {
        return Kinds.TryGetValue(name.GetStableHashCode(), out (long, long, long) found) ? found : (0L, 0L, 0L);
    }

    private static void Weigh(ZRoutedRpc.RoutedRPCData message)
    {
        var package = new ZPackage();
        message.Serialize(package);
        Kinds.TryGetValue(message.m_methodHash, out (long Calls, long Bytes, long Content) sum);
        Kinds[message.m_methodHash] = (sum.Calls + 1L, sum.Bytes + package.Size(),
            sum.Content + message.m_parameters.Size());
    }
}
