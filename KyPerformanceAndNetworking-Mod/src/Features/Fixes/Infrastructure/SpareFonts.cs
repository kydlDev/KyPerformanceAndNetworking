// SpareFonts.cs - A letter that a font does not have is taken from another font of the game (FIX-18).

using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

/// <summary>
///     A letter that a font does not have is taken from another font of the game (FIX-18). Without it names in some
///     scripts are only boxes.
/// </summary>
internal static class SpareFonts
{
    private static readonly Dictionary<TMP_FontAsset, List<TMP_FontAsset>> Before = new();

    /// <summary>Once in every world: all fonts are loaded by then.</summary>
    internal static void Share()
    {
        Forget();
        var all = Resources.FindObjectsOfTypeAll<TMP_FontAsset>().Where(one => one != null).ToList();

        // the one with the most letters helps most
        var spare = all.OrderByDescending(one => one.characterTable?.Count ?? 0).ToList();
        foreach (TMP_FontAsset font in all)
        {
            List<TMP_FontAsset> own = font.fallbackFontAssetTable ?? new List<TMP_FontAsset>();
            Before[font] = own;
            font.fallbackFontAssetTable = own.Concat(spare.Where(one => one != font && !own.Contains(one))).ToList();
        }

        WorldFixes.Fonts.Counter.Count(all.Count > 1);
        RuleLog.Verbose($"SpareFonts.Share: {all.Count} font(s)");
    }

    internal static void Forget()
    {
        RuleLog.Verbose($"SpareFonts.Forget: {Before.Count} font(s)");
        foreach (KeyValuePair<TMP_FontAsset, List<TMP_FontAsset>> one in Before.Where(one => one.Key != null))
        {
            one.Key.fallbackFontAssetTable = one.Value;
        }

        Before.Clear();
    }
}
