// HarmonyPatchPart.cs - One Harmony patch class of a feature that can be attached and removed by itself (FND-04).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Integrations.Harmony;
using KyPerformanceAndNetworking.Bootstrap;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     One Harmony patch class of a feature that can be attached and removed by itself (FND-04). It has a Harmony
///     instance of its own, so removing it never touches another feature or another mod.
/// </summary>
internal sealed class HarmonyPatchPart : IPatchPart, IDisposable
{
    private readonly string _consequence;
    private readonly HarmonyLib.Harmony _harmony;
    private readonly Type _patchClass;
    private readonly RivalPatches _rivals;

    /// <param name="feature">The plan's ID of the feature, for example NET-01.</param>
    /// <param name="patchClass">The class with the patch.</param>
    /// <param name="consequence">What the player misses when it fails, for the error line.</param>
    /// <param name="methods">The game methods it patches, as Class.Method.</param>
    internal HarmonyPatchPart(string feature, Type patchClass, string consequence, params string[] methods)
    {
        _patchClass = patchClass;
        _consequence = consequence;
        _harmony = new HarmonyLib.Harmony($"{Plugin.ModGuid}.{feature}.{patchClass.Name}");
        _rivals = new RivalPatches(_harmony);
        Methods = methods;
        SmallMethods.Prepare(patchClass);
        ModLog.Verbose($"HarmonyPatchPart: {_harmony.Id} for {string.Join(", ", methods)}");
    }

    /// <summary>
    ///     The patch adds something and leaves the game's own work alone, so another mod on the same method is no
    ///     reason to stand down.
    /// </summary>
    internal bool WorksBesideOthers { get; set; }

    /// <summary>For good: the patch is out, and the instance of Harmony is given back.</summary>
    public void Dispose()
    {
        ModLog.Verbose($"HarmonyPatchPart.Dispose: {_harmony.Id}");
        Detach();
        ((IDisposable)_harmony).Dispose();
    }

    public string Name => _patchClass.Name;

    public IReadOnlyList<string> Methods { get; }

    public bool Attach()
    {
        bool attached = KyPatches.Apply(_harmony, _patchClass, _consequence);
        ModLog.Verbose($"HarmonyPatchPart.Attach: {_harmony.Id} returns {attached}");
        return attached;
    }

    public bool Detach()
    {
        bool removed = KyPatches.Remove(_harmony);
        _rivals.PutBack();
        ModLog.Verbose($"HarmonyPatchPart.Detach: {_harmony.Id} returns {removed}");
        return removed;
    }

    public string FindRival()
    {
        if (ModSettings.StepsAside)
        {
            _rivals.PutBack();
        }

        // a copy: a patch of the other mod can be taken out on the way
        var mine = new List<MethodBase>(_harmony.GetPatchedMethods());
        string rival = WorksBesideOthers
            ? null
            : mine.Select(RivalInTheWay).FirstOrDefault(found => found != null);
        ModLog.Verbose($"HarmonyPatchPart.FindRival: {_harmony.Id} returns {rival ?? "<none>"}");
        return rival;
    }

    // null when ours works on: alone, beside the other one, or because the other one was moved
    private string RivalInTheWay(MethodBase method)
    {
        Patch[] rivals = RivalPatches.On(method);
        string name = $"{method.DeclaringType?.Name}.{method.Name}";
        string found = $"{string.Join(", ", rivals.Select(rival => rival.owner).Distinct())} changes {name}";
        string inTheWay = null;
        if (rivals.Length > 0)
        {
            RivalAnswer answer = RivalRules.Decide(name, ModSettings.StepsAside, RivalPatches.Shared(rivals));
            if (answer == RivalAnswer.TheOtherMoves && !_rivals.Move(method, rivals))
            {
                // it could not be taken out: as if it were a mod that keeps its part
                answer = RivalRules.Decide(name, false, 0);
            }

            inTheWay = answer == RivalAnswer.WeMakeRoom ? found : null;
            ModLog.Info($"{Name}: {found} too, {Told(answer)}.");
        }

        ModLog.Verbose($"HarmonyPatchPart.RivalInTheWay: {name}, returns {inTheWay ?? "<none>"}");
        return inTheWay;
    }

    private static string Told(RivalAnswer answer)
    {
        string text = answer switch
        {
            RivalAnswer.TheOtherMoves => "its part is out of the way while ours works",
            RivalAnswer.BothStay => "both stay",
            _ => "ours makes room"
        };
        ModLog.Verbose($"HarmonyPatchPart.Told: returns {text}");
        return text;
    }
}
