// SettlingSnow.cs - Snow that settles on buildings is not sent and saved again every second (BIO-01).

using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Buildings.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

/// <summary>
///     Snow that settles on buildings is not sent and saved again every second (BIO-01). In the Deep North the game
///     stores the amount of every single piece once a second for many minutes, and each time it goes to every player
///     near it and into the next save. Stands in the game's method where it reads and stores that amount.
/// </summary>
internal static class SettlingSnow
{
    private static readonly SnowNotes<ZDOID> Notes = new();

    internal static void Store(ZDO record, int name, float amount)
    {
        bool must = Notes.MustStore(record.m_uid, record.GetFloat(name), amount);
        if (must)
        {
            record.Set(name, amount);
        }

        BuildingsFeature.Snow.Counter.Count(must);
        if (RuleLog.Due("SettlingSnow.Store", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SettlingSnow.Store", RuleLog.DetailSeconds, $"SettlingSnow.Store: {amount:0.000}, " +
                $"stored={must}, {Notes.Count} note(s)");
        }
    }

    internal static float Read(ZDO record, int name, float usual)
    {
        float stored = record.GetFloat(name, usual);
        float amount = record.IsOwner() ? Notes.Read(record.m_uid, stored) : stored;
        if (RuleLog.Due("SettlingSnow.Read", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SettlingSnow.Read", RuleLog.DetailSeconds, $"SettlingSnow.Read: returns {amount:0.000}");
        }

        return amount;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"SettlingSnow.Forget: {Notes.Count} note(s)");
        Notes.Clear();
    }
}
