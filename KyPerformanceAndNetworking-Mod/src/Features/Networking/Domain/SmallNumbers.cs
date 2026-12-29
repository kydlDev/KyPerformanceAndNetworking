// SmallNumbers.cs - Angles and speeds in two bytes each (MOT-09).

using System;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>Angles and speeds in two bytes each (MOT-09): 0.006 degrees and one centimetre a second.</summary>
internal static class SmallNumbers
{
    private const float FullTurn = 360f;
    private const float Steps = 65536f;
    private const float PerMetre = 100f;

    internal static ushort Angle(float degrees)
    {
        // Stryker disable once Arithmetic : whole turns fall away below in any case
        double turn = degrees / FullTurn - Math.Floor(degrees / FullTurn);
        ushort result = double.IsNaN(turn) ? (ushort)0 : (ushort)((int)Math.Round(turn * Steps) & ushort.MaxValue);
        return RuleLog.Decision("SmallNumbers.Angle", result);
    }

    internal static float Angle(ushort small)
    {
        return RuleLog.Decision("SmallNumbers.Angle", small * FullTurn / Steps);
    }

    internal static short Speed(float metresPerSecond)
    {
        float steps = float.IsNaN(metresPerSecond) ? 0f : metresPerSecond * PerMetre;
        short result = (short)Math.Max(short.MinValue, Math.Min(short.MaxValue, Math.Round(steps)));
        return RuleLog.Decision("SmallNumbers.Speed", result);
    }

    internal static float Speed(short small)
    {
        return RuleLog.Decision("SmallNumbers.Speed", small / PerMetre);
    }
}
