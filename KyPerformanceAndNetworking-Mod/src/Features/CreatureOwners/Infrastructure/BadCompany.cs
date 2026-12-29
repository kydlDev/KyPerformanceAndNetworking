// BadCompany.cs - Counts creatures whose near players all have a bad PC or a bad line (OWN-13).

using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.CreatureOwners.Domain;

namespace KyPerformanceAndNetworking.Features.CreatureOwners.Infrastructure;

/// <summary>
///     Counts creatures whose near players all have a bad PC or a bad line (OWN-13). Only when that happens often is it
///     worth it that the server runs creatures itself.
/// </summary>
internal static class BadCompany
{
    private const double TellSeconds = 300d;
    private static long _all;
    private static long _bad;

    internal static string Report => $"{_bad} of {_all} looks at creatures found only bad PCs or lines near them";

    internal static void Look(IReadOnlyCollection<PlayerPc> players)
    {
        _all++;
        _bad += HuntedFirst.HasOnlyBadOnes(players) ? 1 : 0;
        if (RuleLog.Due("BadCompany.Look", TellSeconds))
        {
            ModLog.Info($"Creature owners: {Report}.");
            RuleLog.Every("BadCompany.Look", TellSeconds, $"BadCompany.Look: {_bad} of {_all}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"BadCompany.Forget: {Report}");
        _all = 0L;
        _bad = 0L;
    }
}
