// DeletedObjects.cs - The server forgets objects that were deleted long ago (SAV-09).

using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Memory.Domain;

namespace KyPerformanceAndNetworking.Features.Memory.Infrastructure;

/// <summary>
///     The server forgets objects that were deleted long ago (SAV-09). It keeps the list so that nobody brings one back
///     to life; a player who was silent for half a minute is no longer connected, and entries stay half an hour.
/// </summary>
internal static class DeletedObjects
{
    private const float LookEvery = 1f;

    private static readonly AccessTools.FieldRef<ZDOMan, Dictionary<ZDOID, long>> Deleted =
        AccessTools.FieldRefAccess<ZDOMan, Dictionary<ZDOID, long>>("m_deadZDOs");

    private static readonly OldEntries<ZDOID> Old = new();
    private static float _nextLook;

    internal static void Round(float now)
    {
        if (now >= _nextLook && ZNet.instance.IsServer())
        {
            _nextLook = now + LookEvery;
            int forgotten = Old.Forget(Deleted(ZDOMan.instance), now);
            MemoryFeature.Deleted.Counter.Count(forgotten > 0);
        }

        if (RuleLog.Due("DeletedObjects.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DeletedObjects.Round", RuleLog.DetailSeconds, $"DeletedObjects.Round: at {now:0}s, next " +
                $"look at {_nextLook:0}s");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"DeletedObjects.Forget: next look was at {_nextLook:0}s");
        Old.Clear();
        _nextLook = 0f;
    }
}
