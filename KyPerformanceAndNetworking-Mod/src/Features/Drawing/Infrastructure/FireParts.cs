// FireParts.cs - Which parts of many fires are softened; the lab switches each of them alone (REN-40).

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Which parts of many fires are softened (REN-40). The lab switches each of them alone, because only pictures can
///     show which part makes the white, and only a measurement which part costs time.
/// </summary>
internal static class FireParts
{
    /// <summary>The light on the ground and on walls.</summary>
    internal static bool Light { get; set; } = true;

    /// <summary>The round glow around a flame.</summary>
    internal static bool Glow { get; set; } = true;

    /// <summary>The flames, only far away.</summary>
    internal static bool Flame { get; set; } = true;

    /// <summary>Also the flames of a crowd, not only of far fires.</summary>
    internal static bool FlameOfCrowd { get; set; }

    /// <summary>The shadows that a lamp throws.</summary>
    internal static bool LampShadow { get; set; } = true;

    /// <summary>The shadow of the wood in the sun.</summary>
    internal static bool WoodShadow { get; set; } = true;

    internal static string Text()
    {
        return RuleLog.Decision("FireParts.Text", $"light={Light}, glow={Glow}, flame={Flame}, flame of a " +
                                                  $"crowd={FlameOfCrowd}, shadows of lamps={LampShadow}, of " +
                                                  $"wood={WoodShadow}");
    }
}
