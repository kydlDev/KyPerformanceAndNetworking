// StoneLookPatch.cs - A stone that has its own look is not asked four more times (SIM-37).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     A stone that has its own look is not asked four more times (SIM-37). The number it comes from is saved with the
///     stone and never changes.
/// </summary>
[HarmonyPatch(typeof(RandomMaterialValues), "CheckMaterial")]
internal static class StoneLookPatch
{
    private const string Check = "CheckMaterial";

    private static readonly AccessTools.FieldRef<RandomMaterialValues, bool> IsSet =
        AccessTools.FieldRefAccess<RandomMaterialValues, bool>("m_isSet");

    internal static void Postfix(RandomMaterialValues __instance)
    {
        bool done = IsSet(__instance);
        if (done)
        {
            __instance.CancelInvoke(Check);
        }

        BuildingsFeature.Looks.Counter.Count(done);
        if (RuleLog.Due("StoneLookPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("StoneLookPatch", RuleLog.DetailSeconds, $"StoneLookPatch: {__instance.name}, done={done}");
        }
    }
}
