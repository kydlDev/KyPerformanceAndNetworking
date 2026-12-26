// MapFog.cs - Of the fog on the map only the uncovered part goes to the graphics card (REN-30).

using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Panels.Domain;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Features.Panels.Infrastructure;

/// <summary>
///     Of the fog on the map only the uncovered part goes to the graphics card (REN-30). The game sends the whole
///     picture, 8 MB, every time a player uncovers a few points.
/// </summary>
internal static class MapFog
{
    private const int Step = 64;
    private static readonly ChangedPart Part = new();
    private static Texture2D _piece;

    /// <summary>A point of the map was uncovered.</summary>
    internal static void Seen(int x, int y)
    {
        Part.Add(x, y);
        if (RuleLog.Due("MapFog.Seen", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MapFog.Seen", RuleLog.DetailSeconds, $"MapFog.Seen: {x}/{y}");
        }
    }

    /// <summary>Instead of the game's call that sends all of it.</summary>
    internal static void Send(Texture2D fog)
    {
        bool part = Part.Pays(fog.width, fog.height) && fog.mipmapCount == 1 &&
                    (SystemInfo.copyTextureSupport & CopyTextureSupport.Basic) != 0;
        if (part)
        {
            Make(fog);
            _piece.SetPixels(0, 0, Part.Wide, Part.High, fog.GetPixels(Part.Left, Part.Bottom, Part.Wide, Part.High));
            _piece.Apply(false);
            Graphics.CopyTexture(_piece, 0, 0, 0, 0, Part.Wide, Part.High, fog, 0, 0, Part.Left, Part.Bottom);
        }
        else
        {
            fog.Apply();
        }

        PanelsFeature.Fog.Counter.Count(!part);
        if (RuleLog.Due("MapFog.Send", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MapFog.Send", RuleLog.DetailSeconds, $"MapFog.Send: {Part.Wide}x{Part.High}, part={part}");
        }

        Part.Clear();
    }

    internal static void Forget()
    {
        ModLog.Verbose($"MapFog.Forget: piece={_piece != null}");
        Object.Destroy(_piece);
        _piece = null;
        Part.Clear();
    }

    // it only grows, so walking on needs no new one
    private static void Make(Texture2D fog)
    {
        bool fits = _piece != null && _piece.width >= Part.Wide && _piece.height >= Part.High &&
                    _piece.graphicsFormat == fog.graphicsFormat;
        if (!fits)
        {
            Object.Destroy(_piece);
            int side = (Mathf.Max(Part.Wide, Part.High) / Step + 1) * Step;
            _piece = new Texture2D(side, side, fog.graphicsFormat, TextureCreationFlags.None);
            ModLog.Verbose($"MapFog.Make: {side} points, {fog.graphicsFormat}");
        }
    }
}
