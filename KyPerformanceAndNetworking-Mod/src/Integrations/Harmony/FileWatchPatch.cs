// FileWatchPatch.cs - Folders that mods watch are looked at every five seconds instead of all the time (C09).

using System.Reflection;
using HarmonyLib;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.GameStart.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Folders that mods watch are looked at every five seconds instead of all the time (C09).</summary>
[HarmonyPatch]
internal static class FileWatchPatch
{
    // the class is hidden inside the framework, so its name is all there is
    internal static MethodBase TargetMethod()
    {
        MethodBase method = AccessTools.DeclaredMethod(AccessTools.TypeByName("System.IO.DefaultWatcher"),
            "UpdateDataAndDispatch");
        RuleLog.Decision("FileWatchPatch.TargetMethod", method != null);
        return method;
    }

    // false as an answer of the framework means: go on watching this folder
    internal static bool Prefix(object data, bool dispatch, ref bool __result)
    {
        bool looks = FileWatch.MayLook(data, dispatch);
        __result = __result && looks;
        if (RuleLog.Take("FileWatchPatch", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"FileWatchPatch: looks={looks}");
        }

        return looks;
    }
}
