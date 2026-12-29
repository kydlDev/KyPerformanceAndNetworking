// EqualPieces.cs - Heavy equal pieces are drawn as copies by the graphics card (REN-22). Off until it is proven.

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Heavy equal pieces are drawn as copies by the graphics card (REN-22). A block of buildings joins its pieces into
///     one model, so each stone of the Ashlands lies in memory again and again. Here the model of a heavy piece lies
///     there once, and one order draws all of its copies in a block.
/// </summary>
internal static class EqualPieces
{
    private const string Together = "INSTANCING_ON";
    private static readonly HashSet<CopyGroup> Shown = new();
    private static readonly Dictionary<Material, bool> Known = new();
    private static readonly HashSet<Material> Switched = new();

    internal static bool On { get; private set; }

    /// <summary>How many copies are drawn now, and with how many models.</summary>
    internal static string Text => $"{Shown.Sum(group => group.Count)} equal piece(s) drawn as copies of " +
                                   $"{Shown.Count} model(s)";

    internal static void Begin()
    {
        On = SystemInfo.supportsInstancing;
        FarBuildings.Forget();
        ModLog.Verbose($"EqualPieces.Begin: on={On}");
    }

    internal static void End()
    {
        On = false;
        FarBuildings.Forget();
        ModLog.Verbose($"EqualPieces.End: on={On}");
    }

    /// <summary>What is drawn this way is drawn anew in every frame.</summary>
    internal static void Round(float now)
    {
        bool byCard = CardCopies.Draw(Shown);
        foreach (CopyGroup group in Shown.Where(one => !byCard))
        {
            group.Draw();
        }

        EqualPiecesFeature.Copies.Counter.Count(Shown.Count > 0);
        if (RuleLog.Due("EqualPieces.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EqualPieces.Round", RuleLog.DetailSeconds, $"EqualPieces.Round: at {now:0}s, {Text}");
        }
    }

    internal static void Show(IEnumerable<CopyGroup> groups, bool shown)
    {
        if (shown)
        {
            Shown.UnionWith(groups);
        }
        else
        {
            Shown.ExceptWith(groups);
        }

        CardCopies.News();
        RuleLog.Decision("EqualPieces.Show", Shown.Count);
    }

    /// <summary>Can this material draw copies? A shader without it would draw all of them in one place.</summary>
    internal static bool Fits(Material material)
    {
        bool fits = false;
        if (On && !Known.TryGetValue(material, out fits))
        {
            fits = material.shader.isSupported && material.shader.keywordSpace.keywordNames.Contains(Together);
            Known[material] = fits;
            if (fits && !material.enableInstancing)
            {
                material.enableInstancing = true;
                Switched.Add(material);
            }
        }

        return RuleLog.Decision("EqualPieces.Fits", fits);
    }

    internal static void Forget()
    {
        ModLog.Verbose($"EqualPieces.Forget: {Text}");
        Shown.Clear();
        Known.Clear();
        foreach (Material material in Switched.Where(material => material != null))
        {
            material.enableInstancing = false;
        }

        Switched.Clear();
    }
}
