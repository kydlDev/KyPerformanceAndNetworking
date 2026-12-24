// SendStamp.cs - Your own figure says when it was where it is (MOT-01).

using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Motion.Infrastructure;

/// <summary>
///     Your own figure says when it was where it is (MOT-01), so others can take out uneven delays. Only players: their
///     records are never saved with the world.
/// </summary>
internal static class SendStamp
{
    internal const double PerSecond = 1000d;

    internal static readonly int Field = "KyPAN_sent".GetStableHashCode();
    private static Vector3 _told;

    internal static void Round(float now)
    {
        Player own = Player.m_localPlayer;
        ZDO record = own == null ? null : ZDOMan.instance.GetZDO(own.GetZDOID());
        bool stamps = record != null && record.IsOwner() && ZNet.instance.GetNrOfPlayers() > 1 &&
                      !own.transform.position.Equals(_told);
        if (stamps)
        {
            _told = own.transform.position;
            record.Set(Field, (int)(Time.timeAsDouble * PerSecond) + 1);
        }

        if (RuleLog.Due("SendStamp.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendStamp.Round", RuleLog.DetailSeconds, $"SendStamp.Round: at {now:0}s, stamps={stamps}");
        }
    }
}
