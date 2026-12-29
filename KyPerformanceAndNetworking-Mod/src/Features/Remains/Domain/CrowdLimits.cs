// CrowdLimits.cs - The nearest few of many things (CRW-06, CRW-08).

using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.Remains.Domain;

/// <summary>The nearest few of many things (CRW-06, CRW-08).</summary>
internal static class CrowdLimits
{
    /// <summary>Bodies of others that are drawn and fall by themselves.</summary>
    internal const int Bodies = 10;

    internal const float BodyMetres = 35f;

    /// <summary>Names above graves and players.</summary>
    internal const int Names = 12;

    internal const float NameMetres = 20f;

    /// <summary>Shadows of graves end here, their sparks earlier.</summary>
    internal const float ShadowMetres = 25f;

    internal const float SparkMetres = 15f;

    /// <summary>Expected outcome: at most so many, none farther away than this.</summary>
    internal static HashSet<T> Of<T>(IEnumerable<(T Thing, float Metres)> all, int most, float metres)
    {
        return RuleLog.Decision("CrowdLimits.Of", new HashSet<T>(all.Where(one => one.Metres <= metres)
            .OrderBy(one => one.Metres).Take(most).Select(one => one.Thing)));
    }
}
