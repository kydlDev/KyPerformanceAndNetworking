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
    private const int MatrixNumbers = 16;

    /// Call it while no block is drawn as one (blockMemory -1). Returns how many pieces are the same, differ, or are
    /// not told by their record; the log has the kinds.
    [TestHook("KyPerformanceAndNetworking.recordParts")]
    private static string RecordPartsHere(float distance)
    {
        float tangent = Mathf.Tan(Utils.GetMainCamera().fieldOfView * 0.5f * Mathf.Deg2Rad);
        var all = WearNTear.GetAllInstances().Where(PieceParts.IsPlain)
            .Select(piece => Compare(piece, tangent, distance)).ToList();
        foreach (IGrouping<string, (Answer What, string Kind, string Why)> kind in all.Where(one => one.Why.Length > 0)
                     .GroupBy(one => $"{one.Kind}: {one.Why}").OrderByDescending(kind => kind.Count()).Take(Shown))
        {
            ModLog.Info($"RecordParts: {kind.Count()} x {kind.Key}");
        }

        foreach (IGrouping<string, (Answer What, string Kind, string Why)> reason in all
                     .GroupBy(one => one.Why.Split(':')[0]).OrderByDescending(reason => reason.Count()))
        {
            ModLog.Info($"RecordParts: {reason.Count()} in all: {(reason.Key.Length == 0 ? "same" : reason.Key)}");
        }

        string text = $"same {all.Count(one => one.What == Answer.Same)}, differ " +
                      $"{all.Count(one => one.What == Answer.Differs)}, not told " +
                      $"{all.Count(one => one.What == Answer.Silent)}, single anyway " +
                      $"{all.Count(one => one.What == Answer.Alone)}, at {distance:0} m";
        ModLog.Info($"RecordParts: {text}");
        return text;
    }

    private static (Answer What, string Kind, string Why) Compare(WearNTear piece, float tangent, float distance)
    {
        ZDO record = piece.GetComponent<ZNetView>().GetZDO();
        string kind = Utils.GetPrefabName(piece.gameObject);
        List<PieceParts.Part> real = PieceParts.Of(piece, tangent, distance, null);
        List<PieceParts.Part> told = RecordParts.Of(record, tangent, distance);
        (Answer What, string Kind, string Why) result = (Answer.Alone, kind, "stays single anyway");
        if (real != null && told == null)
        {
            result = (Answer.Silent, kind, $"not told, {RecordParts.WhyNot(record)}");
        }
        else if (real != null)
        {
            string why = Why(real, told);
            result = (why.Length == 0 ? Answer.Same : Answer.Differs, kind, why);
        }
        else
        {
            // it is never drawn together with others
        }

        if (result.What == Answer.Differs)
        {
            ModLog.Info($"RecordParts example: {piece.name} at {record.GetPosition()}, {result.Why}: " +
                        $"{RecordParts.Numbers(record)}");
        }

        return result;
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
        return Enumerable.Range(0, MatrixNumbers).Max(i => Mathf.Abs(one[i] - other[i]));
    }

    private enum Answer
    {
        Alone,
        Silent,
        Same,
        Differs
    }
}
