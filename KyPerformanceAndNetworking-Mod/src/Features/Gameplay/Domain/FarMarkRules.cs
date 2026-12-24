// FarMarkRules.cs - Is a saved object wrongly marked as visible from afar? (FIX-30)

namespace KyPerformanceAndNetworking.Features.Gameplay.Domain;

/// <summary>Is a saved object wrongly marked as visible from afar (FIX-30)?</summary>
internal static class FarMarkRules
{
    /// <summary>
    ///     Expected outcome: true only when the object has the mark and its kind should not have it. Never for a kind
    ///     that is not known, because its mod is missing, and never for an object another player takes care of: his PC
    ///     corrects it by itself.
    /// </summary>
    /// <param name="marked">Does the object have the mark?</param>
    /// <param name="kindHasMark">Does its kind have it? Null when nobody knows the kind.</param>
    /// <param name="othersCare">Does another player take care of it?</param>
    internal static bool IsWrong(bool marked, bool? kindHasMark, bool othersCare)
    {
        bool wrong = marked && kindHasMark == false && !othersCare;
        if (RuleLog.Due("FarMarkRules.IsWrong", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarMarkRules.IsWrong", RuleLog.DetailSeconds, $"FarMarkRules.IsWrong: marked={marked}, " +
                                                                         $"kind={kindHasMark}, others={othersCare}, " +
                                                                         $"returns {wrong}");
        }

        return wrong;
    }
}
