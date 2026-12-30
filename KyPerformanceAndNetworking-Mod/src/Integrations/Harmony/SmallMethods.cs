// SmallMethods.cs - Patches of very small methods also count for code that ran before them (FND-04).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Bootstrap;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     Patches of very small methods also count for code that ran before them (FND-04). The engine builds a method of a
///     few bytes into those that call it, and such a caller never comes to a patch that is attached later: a setting
///     that is switched on during the game did nothing (FIX-33b, 2026-12-30). A method that was patched once is not
///     built in any more, so each small one is patched with nothing at the start, before anybody calls it.
/// </summary>
internal static class SmallMethods
{
    // Mono builds in methods of up to 20 bytes; some more for other versions
    private const int MostBytes = 40;

    private static readonly HarmonyLib.Harmony Start = new($"{Plugin.ModGuid}.small");
    private static readonly HashSet<MethodBase> Known = new();

    /// <summary>Expected outcome: true when the target of this patch was small and is ready now.</summary>
    internal static bool Prepare(Type patchClass)
    {
        bool ready = false;
        try
        {
            MethodBase target = TargetOf(patchClass);
            if (target != null && Known.Add(target) && IsSmall(target))
            {
                Start.Patch(target, new HarmonyMethod(typeof(SmallMethods), nameof(Nothing)));
                Start.Unpatch(target, HarmonyPatchType.Prefix, Start.Id);
                ready = true;
                ModLog.Info($"SmallMethods.Prepare: {target.DeclaringType?.Name}.{target.Name} for {patchClass.Name}");
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"SmallMethods.Prepare: {patchClass.Name} may miss calls when it is switched on during the " +
                        $"game - {ex.GetType().FullName}: {ex.Message}");
        }

        return ready;
    }

    private static bool IsSmall(MethodBase method)
    {
        int bytes = method.GetMethodBody()?.GetILAsByteArray()?.Length ?? int.MaxValue;
        ModLog.Verbose($"SmallMethods.IsSmall: {method.Name}, {bytes} byte(s)");
        return bytes <= MostBytes;
    }

    // null for a class that looks for its methods itself
    private static MethodBase TargetOf(Type patchClass)
    {
        var target = HarmonyMethod.Merge(patchClass.GetCustomAttributes(true).OfType<HarmonyAttribute>()
            .Select(one => one.info).ToList());
        bool named = target.declaringType != null && target.methodName != null;
        MethodBase result = null;
        if (named && target.methodType == MethodType.Getter)
        {
            result = AccessTools.PropertyGetter(target.declaringType, target.methodName);
        }
        else if (named)
        {
            result = AccessTools.Method(target.declaringType, target.methodName, target.argumentTypes);
        }
        else
        {
            // it looks for its methods itself
        }

        ModLog.Verbose($"SmallMethods.TargetOf: {patchClass.Name}, returns {result?.Name ?? "<none>"}");
        return result;
    }

    // only so that there is a patch; it is taken away again before anybody calls the method
    private static void Nothing()
    {
        ModLog.Verbose($"SmallMethods.Nothing: {Known.Count} method(s) were looked at");
    }
}
