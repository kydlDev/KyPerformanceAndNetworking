// SettledSupport.cs - The support of a piece is stored when it has settled, not at every step (NET-42).

using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Buildings.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

/// <summary>
///     The support of a piece is stored when it has settled, not at every step (NET-42). Every piece that is loaded
///     begins with full support and finds its real value step by step, while its neighbours appear. The game stores
///     each step, and each goes to the server and from there to everybody near: coming to a base of 100,000 pieces a PC
///     sent 30 MB in four minutes, and in the end most records said the same as before (2026-12-27). Whoever takes care
///     of a piece never reads the stored value; for the others an older one is good enough for some seconds.
/// </summary>
internal static class SettledSupport
{
    private const int LooksPerFrame = 1000;

    private static readonly SettleNotes<(ZDO Record, ZDOID Id)> Notes = new();

    /// <summary>Stands in the game's method where it stores the support.</summary>
    internal static void Store(ZDO record, int name, float support)
    {
        bool waits = LifecycleRules.IsAttached(BuildingsFeature.Settled.State);
        if (waits)
        {
            Notes.Note((record, record.m_uid), support, UnityEngine.Time.timeAsDouble);
        }
        else
        {
            record.Set(name, support);
        }

        BuildingsFeature.Settled.Counter.Count(waits);
        if (RuleLog.Due("SettledSupport.Store", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SettledSupport.Store", RuleLog.DetailSeconds, $"SettledSupport.Store: {support:0.0}, " +
                                                                         $"waits={waits}, {Notes.Count} in all");
        }
    }

    internal static void Round(float now)
    {
        int looks = Notes.Round(LooksPerFrame, UnityEngine.Time.timeAsDouble, Put);
        if (RuleLog.Due("SettledSupport.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SettledSupport.Round", RuleLog.DetailSeconds, $"SettledSupport.Round: at {now:0}s, " +
                                                                         $"{looks} looked at, {Notes.Count} wait");
        }
    }

    /// <summary>Switched off or the world ends: what waits is stored now.</summary>
    internal static void Finish()
    {
        ModLog.Verbose($"SettledSupport.Finish: {Notes.Count} waited");
        Notes.Finish(Put);
    }

    // the game itself does nothing when the value is the same as before
    private static void Put((ZDO Record, ZDOID Id) piece, float support)
    {
        bool still = ZDOMan.instance != null && piece.Record.IsValid() && piece.Record.m_uid == piece.Id &&
                     piece.Record.IsOwner();
        if (still)
        {
            piece.Record.Set(ZDOVars.s_support, support);
        }

        if (RuleLog.Due("SettledSupport.Put", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SettledSupport.Put", RuleLog.DetailSeconds, $"SettledSupport.Put: {support:0.0}, still " +
                                                                       $"here={still}");
        }
    }
}
