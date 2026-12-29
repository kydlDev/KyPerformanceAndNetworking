// ChangeRules.cs - The change of the ground that a coarse point of the far land stands for (REN-19).

using System;

namespace KyPerformanceAndNetworking.Features.FarView.Domain;

/// <summary>The change of the ground that a coarse point of the far land stands for (REN-19).</summary>
internal static class ChangeRules
{
    private const float ZoneSide = 64f;

    /// <summary>The average of all points of the zone that lie nearer to this one than to its neighbours.</summary>
    /// <param name="changes">The changes of a zone, row by row, one metre apart.</param>
    /// <param name="x">Metres from the middle of the zone.</param>
    /// <param name="z">Metres from the middle of the zone.</param>
    /// <param name="scale">Metres between two coarse points.</param>
    internal static float Around(float[] changes, float x, float z, float scale)
    {
        int side = (int)Math.Round(Math.Sqrt(changes.Length));
        float step = ZoneSide / (side - 1);
        int reach = Math.Max(0, (int)(scale / 2f / step));
        int column = (int)Math.Round((x + ZoneSide / 2f) / step);
        int row = (int)Math.Round((z + ZoneSide / 2f) / step);
        float sum = 0f;
        int count = 0;
        for (int i = Math.Max(0, row - reach); i <= Math.Min(side - 1, row + reach); i++)
        {
            for (int j = Math.Max(0, column - reach); j <= Math.Min(side - 1, column + reach); j++)
            {
                sum += changes[i * side + j];
                count++;
            }
        }

        return RuleLog.Decision("ChangeRules.Around", count == 0 ? 0f : sum / count);
    }
}
