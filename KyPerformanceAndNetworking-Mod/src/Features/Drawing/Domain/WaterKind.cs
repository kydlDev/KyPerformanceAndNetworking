// WaterKind.cs - Which tiles of water look exactly the same (REN-25).

using System.Globalization;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>Which tiles of water look exactly the same (REN-25).</summary>
internal static class WaterKind
{
    /// <summary>
    ///     A name for all that the game sets on the material of one tile: its depth at four corners and the wind.
    /// </summary>
    internal static string Of(string material, float[] depths, bool wind)
    {
        string corners = string.Join("|", depths.Select(one => one.ToString("R", CultureInfo.InvariantCulture)));
        return RuleLog.Decision("WaterKind.Of", $"{material}|{wind}|{corners}");
    }
}
