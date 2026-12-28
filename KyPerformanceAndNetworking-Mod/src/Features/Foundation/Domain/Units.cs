// Units.cs - Numbers that mean the same everywhere (FND-01).

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>Numbers that mean the same everywhere (FND-01).</summary>
internal static class Units
{
    /// <summary>Seconds to milliseconds.</summary>
    internal const float MsPerSecond = 1000f;

    internal const float SecondsPerMinute = 60f;

    /// <summary>A share of 1 as percent.</summary>
    internal const float Percent = 100f;

    internal const float Half = 0.5f;
    internal const int Twice = 2;

    /// <summary>A list that was too short gets a quarter more than it needs.</summary>
    internal const int Quarter = 4;

    /// <summary>Bytes shifted by so many bits are megabytes.</summary>
    internal const int MegabyteBits = 20;

    internal const int BytesPerKilobyte = 1024;
}
