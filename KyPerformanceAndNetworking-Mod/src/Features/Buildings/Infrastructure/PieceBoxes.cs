// PieceBoxes.cs - The boxes with which the game asks what a piece touches (SIM-01).

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

/// <summary>The boxes with which the game asks what a piece touches (SIM-01).</summary>
internal static class PieceBoxes
{
    private static readonly List<(Vector3 At, Vector3 Half, Quaternion Turn)> Boxes = new();
    private static readonly Action<WearNTear, List<(Vector3 At, Vector3 Half, Quaternion Turn)>> Read = Reader();
    private static int _mask;

    /// <summary>The layers of the game's check.</summary>
    internal static int Mask
    {
        get
        {
            _mask = _mask != 0
                ? _mask
                : LayerMask.GetMask("piece", "Default", "static_solid", "Default_small", "terrain");
            if (RuleLog.Due("PieceBoxes.Mask", RuleLog.DetailSeconds))
            {
                RuleLog.Every("PieceBoxes.Mask", RuleLog.DetailSeconds, $"PieceBoxes.Mask: returns {_mask}");
            }

            return _mask;
        }
    }

    /// <summary>
    ///     Expected outcome: nothing for a piece that the game has not checked yet. The list is good until the next
    ///     call.
    /// </summary>
    internal static List<(Vector3 At, Vector3 Half, Quaternion Turn)> Of(WearNTear piece)
    {
        Boxes.Clear();
        Read(piece, Boxes);
        if (RuleLog.Due("PieceBoxes.Of", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PieceBoxes.Of", RuleLog.DetailSeconds, $"PieceBoxes.Of: {piece.name}, returns " +
                                                                  $"{Boxes.Count} box(es)");
        }

        return Boxes;
    }

    // the game keeps them in a type of its own that nobody else can name; asked for one by one through reflection, each
    // number would be a new object, and that hundreds of thousands of times while a large base comes up
    private static Action<WearNTear, List<(Vector3 At, Vector3 Half, Quaternion Turn)>> Reader()
    {
        FieldInfo bounds = AccessTools.Field(typeof(WearNTear), "m_bounds");
        Type bound = AccessTools.Inner(typeof(WearNTear), "BoundData");
        Type box = typeof((Vector3, Vector3, Quaternion));
        Type to = typeof(List<(Vector3, Vector3, Quaternion)>);
        var method = new DynamicMethod("KyPAN_PieceBoxes", null, new[] { typeof(WearNTear), to }, typeof(PieceBoxes),
            true);
        ILGenerator code = method.GetILGenerator();
        LocalBuilder from = code.DeclareLocal(bounds.FieldType);
        LocalBuilder i = code.DeclareLocal(typeof(int));
        LocalBuilder one = code.DeclareLocal(bound);
        Label ask = code.DefineLabel();
        Label next = code.DefineLabel();
        Label end = code.DefineLabel();
        code.Emit(OpCodes.Ldarg_0);
        code.Emit(OpCodes.Ldfld, bounds);
        code.Emit(OpCodes.Stloc, from);
        code.Emit(OpCodes.Ldloc, from);
        code.Emit(OpCodes.Brfalse, end);
        code.Emit(OpCodes.Ldc_I4_0);
        code.Emit(OpCodes.Stloc, i);
        code.Emit(OpCodes.Br, ask);

        // to.Add((from[i].m_pos, from[i].m_size, from[i].m_rot))
        code.MarkLabel(next);
        code.Emit(OpCodes.Ldloc, from);
        code.Emit(OpCodes.Ldloc, i);
        code.Emit(OpCodes.Callvirt, AccessTools.Method(bounds.FieldType, "get_Item"));
        code.Emit(OpCodes.Stloc, one);
        code.Emit(OpCodes.Ldarg_1);
        foreach (string field in new[] { "m_pos", "m_size", "m_rot" })
        {
            code.Emit(OpCodes.Ldloc, one);
            code.Emit(OpCodes.Ldfld, AccessTools.Field(bound, field));
        }

        code.Emit(OpCodes.Newobj, box.GetConstructor(new[] { typeof(Vector3), typeof(Vector3), typeof(Quaternion) }));
        code.Emit(OpCodes.Callvirt, AccessTools.Method(to, "Add"));
        code.Emit(OpCodes.Ldloc, i);
        code.Emit(OpCodes.Ldc_I4_1);
        code.Emit(OpCodes.Add);
        code.Emit(OpCodes.Stloc, i);

        code.MarkLabel(ask);
        code.Emit(OpCodes.Ldloc, i);
        code.Emit(OpCodes.Ldloc, from);
        code.Emit(OpCodes.Callvirt, AccessTools.PropertyGetter(bounds.FieldType, "Count"));
        code.Emit(OpCodes.Blt, next);
        code.MarkLabel(end);
        code.Emit(OpCodes.Ret);
        ModLog.Verbose($"PieceBoxes.Reader: reads {bounds.FieldType} without copies");
        return (Action<WearNTear, List<(Vector3 At, Vector3 Half, Quaternion Turn)>>)method.CreateDelegate(
            typeof(Action<WearNTear, List<(Vector3 At, Vector3 Half, Quaternion Turn)>>));
    }
}
