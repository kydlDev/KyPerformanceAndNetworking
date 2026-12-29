// IdleSoundPatch.cs - The idle sound of an animal stays on the PC that makes it (NET-46).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     The idle sound of an animal stays on the PC that makes it (NET-46). Every PC near the animal rolls the dice for
///     its idle sounds by itself, and the game also sends each of them to all others as an object of its own: with
///     three players there are three times as many. Without a network object everybody still hears his own ones.
/// </summary>
// kydl:read-only-observer - it only decides that the sound is no network object; the creature itself does not change.
[HarmonyPatch(typeof(BaseAI), "DoIdleSound")]
internal static class IdleSoundPatch
{
    internal static void Prefix(out bool __state)
    {
        __state = ZNetView.m_forceDisableInit;
        ZNetView.m_forceDisableInit = true;
        RecordUnits.IdleSounds.Counter.Count(true);
        if (RuleLog.Due("IdleSoundPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("IdleSoundPatch", RuleLog.DetailSeconds, $"IdleSoundPatch: was already off={__state}");
        }
    }

    // also after an error: with this left on nothing in the world would get a record any more
    internal static void Finalizer(bool __state)
    {
        ZNetView.m_forceDisableInit = __state;
        if (RuleLog.Due("IdleSoundPatch.Finalizer", RuleLog.DetailSeconds))
        {
            RuleLog.Every("IdleSoundPatch.Finalizer", RuleLog.DetailSeconds, $"IdleSoundPatch.Finalizer: {__state}");
        }
    }
}
