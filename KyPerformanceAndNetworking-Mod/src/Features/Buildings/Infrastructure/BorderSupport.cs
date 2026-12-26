// BorderSupport.cs - A piece that is left behind keeps the support it has (NET-33).

using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

/// <summary>
///     A piece that is left behind keeps the support it has (NET-33). The game stores full support for every piece as
///     soon as its owner is too far away to check it, and the real value again after the next look: twice for each
///     piece of a base, sent and saved both times. Nobody reads it meanwhile: a piece that is loaded begins with full
///     support in any case, and one without an owner counts as fully supported.
/// </summary>
internal static class BorderSupport
{
    /// <summary>Stands in the game's method where it stores full support for a piece that is too far away.</summary>
    internal static void Store(ZDO record, int name, float full)
    {
        bool stores = !LifecycleRules.IsAttached(BuildingsFeature.Border.State);
        if (stores)
        {
            record.Set(name, full);
        }

        BuildingsFeature.Border.Counter.Count(stores);
        if (RuleLog.Due("BorderSupport.Store", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BorderSupport.Store", RuleLog.DetailSeconds, $"BorderSupport.Store: {full:0}, " +
                                                                        $"stored={stores}");
        }
    }
}
