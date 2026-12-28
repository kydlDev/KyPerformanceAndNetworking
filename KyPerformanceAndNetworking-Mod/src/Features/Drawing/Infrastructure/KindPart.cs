// KindPart.cs - One model of a kind of building piece, as the game would place it (REN-36).

using System.Collections.Generic;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>One model of a kind of building piece, as the game would place it (REN-36).</summary>
internal sealed class KindPart
{
    private const int PlaceColumn = 3;
    
    // how the game makes the dice of a piece from its place
    private const float DiceY = 10f;
    private const float DiceZ = 100f;
    
    internal Mesh Mesh { get; set; }

    internal Material[] Materials { get; set; }

    internal MeshRenderer Model { get; set; }

    /// <summary>In which of the three looks is it seen: new, worn, broken?</summary>
    internal bool[] Looks { get; set; }

    /// <summary>From the piece to the model, or to the thing that is turned by chance.</summary>
    internal Matrix4x4 Before { get; set; }

    /// <summary>Turned by chance, but always the same way at the same place; null for most.</summary>
    internal RandomPieceRotation Turn { get; set; }

    internal Vector3 TurnScale { get; set; }

    /// <summary>From the turned thing to the model.</summary>
    internal Matrix4x4 After { get; set; }

    /// <summary>Its texture is moved by a number in the record; null for most.</summary>
    internal RandomMaterialValues Moved { get; set; }

    /// <summary>The group that chooses by distance; null when it is always seen.</summary>
    internal LODGroup Group { get; set; }

    internal HashSet<int> Steps { get; } = new();

    /// <summary>Where is it in the world?</summary>
    /// <param name="root">The place of the piece.</param>
    internal Matrix4x4 At(Matrix4x4 root)
    {
        Matrix4x4 at = root * Before;
        if (Turn != null)
        {
            at = at * Matrix4x4.TRS(Vector3.zero, TurnAt(at.GetColumn(PlaceColumn)), TurnScale) * After;
        }

        if (RuleLog.Due("KindPart.At", RuleLog.DetailSeconds))
        {
            RuleLog.Every("KindPart.At", RuleLog.DetailSeconds, $"KindPart.At: {Mesh.name}, turned={Turn != null}");
        }

        return at;
    }

    // the same numbers in the same order as in the game, and the game's own chance goes on as if nothing was asked
    private Quaternion TurnAt(Vector3 place)
    {
        Random.State before = Random.state;
        Random.InitState((int)place.x * (int)(place.y * DiceY) * (int)(place.z * DiceZ));
        float x = Turn.m_rotateX ? Random.Range(0, Turn.m_stepsX) * 360f / Turn.m_stepsX : 0f;
        float y = Turn.m_rotateY ? Random.Range(0, Turn.m_stepsY) * 360f / Turn.m_stepsY : 0f;
        float z = Turn.m_rotateZ ? Random.Range(0, Turn.m_stepsZ) * 360f / Turn.m_stepsZ : 0f;
        Random.state = before;
        if (RuleLog.Due("KindPart.TurnAt", RuleLog.DetailSeconds))
        {
            RuleLog.Every("KindPart.TurnAt", RuleLog.DetailSeconds, $"KindPart.TurnAt: {place}, {x}/{y}/{z}");
        }

        return Quaternion.Euler(x, y, z);
    }
}
