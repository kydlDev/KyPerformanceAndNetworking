// Delivery.cs - Messages for the owner of an object: which ones, and the three places they are looked at (OWN-06,
// OWN-07).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     Messages for the owner of an object: which ones, and the three places they are looked at (OWN-06, OWN-07).
/// </summary>
internal static class Delivery
{
    private static readonly AccessTools.FieldRef<ZRoutedRpc, int> NextNumber =
        AccessTools.FieldRefAccess<ZRoutedRpc, int>("m_rpcMsgID");

    private static readonly Postman<ZRoutedRpc.RoutedRPCData, ZDOID> Post = new(new GamePost());
    private static readonly Dictionary<int, double> Known = new();

    private static double Now => Time.realtimeSinceStartupAsDouble;

    /// <summary>The server has a message for the owner of an object in its hands. Read it, do not change it.</summary>
    internal static Action<ZRoutedRpc.RoutedRPCData> Seen { get; set; }

    /// <summary>A message came for a thing that does not stand on this PC; it waits for it.</summary>
    internal static Action<ZDOID> Late { get; set; }

    /// <summary>
    ///     An object of this PC wants to tell its owner something. Expected outcome: true when it waits here.
    /// </summary>
    internal static bool Leaves(ZNetView view, string method, object[] parameters)
    {
        ZDO record = view.GetZDO();
        bool taken = false;
        if (record != null && OwnerMessages.All.TryGetValue(method, out double patience) && MayWait(record))
        {
            ref int number = ref NextNumber(ZRoutedRpc.instance);
            var message = new ZRoutedRpc.RoutedRPCData
            {
                m_msgID = ZDOMan.GetSessionID() + number,
                m_senderPeerID = ZDOMan.GetSessionID(),
                m_targetPeerID = record.GetOwner(),
                m_targetZDO = record.m_uid,
                m_methodHash = method.GetStableHashCode()
            };
            number++;
            ZRpc.Serialize(parameters, ref message.m_parameters);
            taken = Post.Leaves(LetterOf(message, patience), Now);
        }

        if (RuleLog.Due("Delivery.Leaves", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Delivery.Leaves", RuleLog.DetailSeconds, $"Delivery.Leaves: {method}, returns {taken}");
        }

        return taken;
    }

    /// <summary>The server got a message for somebody. Expected outcome: true when it is taken care of here.</summary>
    internal static bool Passes(ZPackage package)
    {
        int start = package.GetPos();
        var message = new ZRoutedRpc.RoutedRPCData();
        message.Deserialize(package);
        package.SetPos(start);
        bool taken = false;
        if (!message.m_targetZDO.IsNone() && IsKnown(message.m_methodHash, out double patience))
        {
            Seen?.Invoke(message);
            taken = Post.Passes(LetterOf(message, patience), message.m_targetPeerID, Now);
        }

        if (RuleLog.Due("Delivery.Passes", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Delivery.Passes", RuleLog.DetailSeconds, $"Delivery.Passes: returns {taken}");
        }

        return taken;
    }

    /// <summary>A message arrived on this PC. Expected outcome: true when the game may act on it now.</summary>
    internal static bool Arrives(ZRoutedRpc.RoutedRPCData message)
    {
        bool act = true;
        if (!message.m_targetZDO.IsNone() && IsKnown(message.m_methodHash, out double patience))
        {
            Letter<ZRoutedRpc.RoutedRPCData, ZDOID> letter = LetterOf(message, patience);
            letter.CameToAll = message.m_targetPeerID == 0L;
            letter.CameToMe = !letter.CameToAll;
            act = Post.Arrives(letter, Now);
            if (!act)
            {
                Late?.Invoke(message.m_targetZDO);
            }
        }

        if (RuleLog.Due("Delivery.Arrives", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Delivery.Arrives", RuleLog.DetailSeconds, $"Delivery.Arrives: returns {act}");
        }

        return act;
    }

    internal static void Round()
    {
        if (Post.Waiting > 0)
        {
            Post.Round(Now);
        }

        if (RuleLog.Due("Delivery.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Delivery.Round", RuleLog.DetailSeconds, $"Delivery.Round: {Post.Waiting} waiting");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"Delivery.Forget: {Post.Waiting} waiting");
        Post.Clear();
    }

    // the usual case is asked first, so that nothing is written twice: the owner is somebody else, and a player's PC
    // cannot know more
    private static bool MayWait(ZDO record)
    {
        return RuleLog.Decision("Delivery.MayWait", ZNet.instance.IsServer() ? !record.IsOwner() : !record.HasOwner());
    }

    private static bool IsKnown(int method, out double patience)
    {
        if (Known.Count == 0)
        {
            foreach (KeyValuePair<string, double> one in OwnerMessages.All)
            {
                Known[one.Key.GetStableHashCode()] = one.Value;
            }
        }

        bool known = Known.TryGetValue(method, out patience);
        if (RuleLog.Due("Delivery.IsKnown", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Delivery.IsKnown", RuleLog.DetailSeconds, $"Delivery.IsKnown: {method}, returns {known}");
        }

        return known;
    }

    private static Letter<ZRoutedRpc.RoutedRPCData, ZDOID> LetterOf(ZRoutedRpc.RoutedRPCData message,
        double patience)
    {
        if (RuleLog.Due("Delivery.LetterOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Delivery.LetterOf", RuleLog.DetailSeconds,
                $"Delivery.LetterOf: message {message.m_msgID} about {message.m_targetZDO}, patience {patience:0.0}s");
        }

        return new Letter<ZRoutedRpc.RoutedRPCData, ZDOID>
        {
            Content = message,
            Id = message.m_msgID,
            About = message.m_targetZDO,
            Patience = patience
        };
    }
}
