// RecordTestHooks.cs - the DrakesTestLab hook that compares pieces with what their records say about their look.

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hook that compares every wall, floor, beam and roof here with what its record says about its look
///     (REN-36). Only when all are the same may far buildings be drawn from their records.
/// </summary>
internal static class RecordTestHooks
{
    private const float Close = 0.002f;
    private const int Shown = 30;

    /// Call it while no block is drawn as one (blockMemory -1). Returns how many pieces are the same, differ, or are
    /// not told by their record; the log has the kinds.
    [TestHook("KyPerformanceAndNetworking.recordParts")]
    private static string RecordPartsHere(float distance)
    {
        float tangent = Mathf.Tan(Utils.GetMainCamera().fieldOfView * 0.5f * Mathf.Deg2Rad);
        var counts = new Dictionary<string, int>();
        var reasons = new Dictionary<string, int>();
        int examples = 0;
        int same = 0, differ = 0, silent = 0, alone = 0;
        foreach (WearNTear piece in WearNTear.GetAllInstances().Where(PieceParts.IsPlain).ToList())
        {
            List<PieceParts.Part> real = PieceParts.Of(piece, tangent, distance, null);
            List<PieceParts.Part> told = RecordParts.Of(piece.GetComponent<ZNetView>().GetZDO(), tangent, distance);
            ZDO record = piece.GetComponent<ZNetView>().GetZDO();
            string why = real == null ? "stays single anyway" : Why(real, told);
            why = why == "not told" ? $"not told, {RecordParts.WhyNot(record)}" : why;
            if (told != null && real != null && why.Length > 0 && ++examples <= Shown)
            {
                ModLog.Info($"RecordParts example: {piece.name} at {record.GetPosition()}, {why}: " +
                            $"{RecordParts.Numbers(record)}");
            }

            string reason = why.Split(':')[0];
            reasons[reason] = (reasons.TryGetValue(reason, out int before) ? before : 0) + 1;
            string kind = $"{Utils.GetPrefabName(piece.gameObject)}: {why}";
            alone += real == null ? 1 : 0;
            silent += real != null && told == null ? 1 : 0;
            same += real != null && why.Length == 0 ? 1 : 0;
            differ += real != null && told != null && why.Length > 0 ? 1 : 0;
            counts[kind] = (counts.TryGetValue(kind, out int count) ? count : 0) + 1;
        }

        foreach (KeyValuePair<string, int> one in counts.Where(one => !one.Key.EndsWith(": "))
                     .OrderByDescending(one => one.Value).Take(Shown))
        {
            ModLog.Info($"RecordParts: {one.Value} x {one.Key}");
        }

        foreach (KeyValuePair<string, int> one in reasons.OrderByDescending(one => one.Value))
        {
            ModLog.Info($"RecordParts: {one.Value} in all: {(one.Key.Length == 0 ? "same" : one.Key)}");
        }

        string text = $"same {same}, differ {differ}, not told {silent}, single anyway {alone}, at {distance:0} m";
        ModLog.Info($"RecordParts: {text}");
        return text;
    }

    private static string Why(List<PieceParts.Part> real, List<PieceParts.Part> told)
    {
        var mine = told?.Where(part => part.Drawn).ToList();
        var theirs = real.Where(part => part.Drawn).ToList();
        string why = "";
        if (mine == null)
        {
            why = "not told";
        }
        else if (mine.Count != theirs.Count)
        {
            why = $"{theirs.Count} model(s), told {mine.Count}";
        }
        else
        {
            foreach (PieceParts.Part part in theirs)
            {
                PieceParts.Part twin = mine.Find(one => one.Mesh == part.Mesh && Away(one.At, part.At) < Close);
                PieceParts.Part mesh = mine.Find(one => one.Mesh == part.Mesh);
                string wrong = mesh == null ? "other model" : "other place";
                why = twin != null ? why + Look(part, twin) : wrong;
            }
        }

        return why;
    }

    private static string Look(PieceParts.Part part, PieceParts.Part twin)
    {
        string material = part.Materials.SequenceEqual(twin.Materials) ? "" : "other material ";
        return material + (Vector2.Distance(part.Shift, twin.Shift) < Close ? "" : "other texture place ");
    }

    private static float Away(Matrix4x4 one, Matrix4x4 other)
    {
        return Enumerable.Range(0, 16).Max(i => Mathf.Abs(one[i] - other[i]));
    }
}
