// HeldBlocks.cs - Far blocks of buildings are only a mesh; who needs them gets the real pieces (REN-36).
// kydl:read-only-observer - only asks where creatures and players stand

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Buildings.Infrastructure;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Far blocks of buildings are only a mesh; who needs them gets the real pieces (REN-36, wish of the user
///     2026-12-27). The first way made the mesh and all objects as well, so it cost frames instead of saving some. A
///     block becomes real when the player is nearer than 40 m, or when anybody who stands on a floor, or can break one,
///     is near it. Animals wait until their floor is solid. Next to a mesh block no piece is asked whether something
///     holds it: half of what holds it is not there, and the base would fall apart along the border.
/// </summary>
internal static class HeldBlocks
{
    private const float LookSeconds = 0.25f;

    // an animal waits so long at least: the records of its floor may come after its own
    private const float LeastWait = 1.5f;

    // a piece that cannot be made must not keep an animal away for ever
    private const float LongestWait = 60f;
    private const int Cells = 27;
    private const int PerRow = 3;

    private static readonly Dictionary<(int X, int Y, int Z), bool> Beside = new();
    private static readonly HashSet<(int X, int Y, int Z)> Needed = new();
    private static readonly List<(ZDO Record, float Since)> Waiting = new();
    private static readonly List<RecordBlock> Next = new();
    private static float _lookAt;

    /// <summary>Off: every record becomes an object at once, as before.</summary>
    internal static bool On { get; set; }

    internal static int Animals => Waiting.Count;

    // without the mod's own round over the pieces nobody would leave those at the border alone
    private static bool Works => On && RecordBlocks.On && LifecycleRules.IsAttached(BuildingsFeature.Round.State);

    /// <summary>Does this record wait? Expected outcome: true when no object is made of it now.</summary>
    internal static bool Takes(ZDO record)
    {
        RecordKinds.Kind kind = RecordKinds.Of(record.GetPrefab());
        Vector3 at = record.GetPosition();
        (int X, int Y, int Z) cell = CellRules.CellOf(at.x, at.y, at.z);
        bool takes = kind switch
        {
            RecordKinds.Kind.Piece => TakesPiece(record, cell),
            RecordKinds.Kind.Item => TakesItem(record, cell),
            RecordKinds.Kind.Moves => TakesAnimal(record, cell),
            _ => false
        };
        return RuleLog.Decision("HeldBlocks.Takes", takes);
    }

    /// <summary>Is one of the blocks around this place not real yet?</summary>
    internal static bool IsBeside(Vector3 place)
    {
        bool beside = false;
        if (Works)
        {
            (int X, int Y, int Z) cell = CellRules.CellOf(place.x, place.y, place.z);
            if (!Beside.TryGetValue(cell, out beside))
            {
                beside = Around(cell).Any(RecordBlocks.Has);
                Beside[cell] = beside;
            }
        }

        return RuleLog.Decision("HeldBlocks.IsBeside", beside);
    }

    internal static void Round(float now)
    {
        if (now >= _lookAt && Works)
        {
            _lookAt = now + LookSeconds;
            Beside.Clear();
            FindNeeded();
            Next.Clear();
            Next.AddRange(RecordBlocks.All.Where(block => block.State == BlockState.Held && IsNeeded(block)));
            Next.ForEach(Release);
            LetAnimalsGo(now);
        }

        if (RuleLog.Due("HeldBlocks.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HeldBlocks.Round", RuleLog.DetailSeconds, $"HeldBlocks.Round: {Needed.Count} cell(s) " +
                                                                     $"needed, {Next.Count} released, " +
                                                                     $"{Waiting.Count} animal(s) wait");
        }
    }

    /// <summary>The pieces of the block become objects now.</summary>
    internal static void Release(RecordBlock block)
    {
        block.Become(BlockState.Coming);
        foreach (ZDO record in block.Records)
        {
            SceneBook.Again(record);
        }

        ModLog.Verbose($"HeldBlocks.Release: {block.Place}, {block.Missing} piece(s)");
    }

    /// <summary>All pieces of the block stand there: what lies on them follows.</summary>
    internal static void Stands(RecordBlock block)
    {
        block.Become(BlockState.Real);
        block.TakeLater().ForEach(SceneBook.Again);
        ModLog.Verbose($"HeldBlocks.Stands: {block.Place}");
    }

    internal static void Forget()
    {
        ModLog.Verbose($"HeldBlocks.Forget: {Waiting.Count} animal(s) waited");
        Beside.Clear();
        Needed.Clear();
        Waiting.Clear();
        Next.Clear();
        _lookAt = 0f;
    }

    private static bool TakesPiece(ZDO record, (int X, int Y, int Z) cell)
    {
        bool isNew = !RecordBlocks.TryFind(cell, out RecordBlock block);
        if (isNew)
        {
            block = RecordBlocks.Make(cell);
            block.Become(Works && !IsNeeded(block) ? BlockState.Held : BlockState.Coming);
        }

        block.Add(record, Time.time);
        return RuleLog.Decision("HeldBlocks.TakesPiece", block.State == BlockState.Held && !block.IsSingle(record));
    }

    private static bool TakesItem(ZDO record, (int X, int Y, int Z) cell)
    {
        RecordBlocks.TryFind(cell, out RecordBlock block);
        bool takes = Works && block is { WasHeld: true };
        if (takes)
        {
            block.AddLater(record);
        }

        return RuleLog.Decision("HeldBlocks.TakesItem", takes);
    }

    // near the player floors come before animals anyway, see WaitingAnimals
    private static bool TakesAnimal(ZDO record, (int X, int Y, int Z) cell)
    {
        bool waits = Waiting.Exists(one => one.Record.m_uid == record.m_uid);
        if (Works && !waits && CellRules.Distance(cell, Eye.x, Eye.y, Eye.z) >= RecordRules.Nearest)
        {
            foreach ((int X, int Y, int Z) one in Around(cell))
            {
                Needed.Add(one);
                if (RecordBlocks.TryFind(one, out RecordBlock block) && block.State == BlockState.Held)
                {
                    Release(block);
                }
            }

            Waiting.Add((record, Time.time));
            waits = true;
        }

        return RuleLog.Decision("HeldBlocks.TakesAnimal", waits);
    }

    // the floors around it stand there, or there are none
    private static void LetAnimalsGo(float now)
    {
        for (int i = Waiting.Count - 1; i >= 0; i--)
        {
            (ZDO record, float since) = Waiting[i];
            Vector3 at = record.GetPosition();
            bool solid = !Around(CellRules.CellOf(at.x, at.y, at.z)).Any(RecordBlocks.Has);
            float waited = now - since;
            if (!record.IsValid() || (waited >= LeastWait && solid) || waited >= LongestWait)
            {
                SceneBook.Create(record);
                Waiting.RemoveAt(i);
            }
        }

        if (RuleLog.Due("HeldBlocks.LetAnimalsGo", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HeldBlocks.LetAnimalsGo", RuleLog.DetailSeconds, $"HeldBlocks.LetAnimalsGo: " +
                                                                            $"{Waiting.Count} still wait");
        }
    }

    // everybody who stands on something or can break it, and those who wait for their floor
    private static void FindNeeded()
    {
        Needed.Clear();
        foreach (Character one in Character.GetAllCharacters())
        {
            Need(one.transform.position);
        }

        Waiting.ForEach(one => Need(one.Record.GetPosition()));
        if (RuleLog.Due("HeldBlocks.FindNeeded", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HeldBlocks.FindNeeded", RuleLog.DetailSeconds, $"HeldBlocks.FindNeeded: {Needed.Count}");
        }
    }

    private static void Need(Vector3 at)
    {
        Needed.UnionWith(Around(CellRules.CellOf(at.x, at.y, at.z)));
        if (RuleLog.Due("HeldBlocks.Need", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HeldBlocks.Need", RuleLog.DetailSeconds, $"HeldBlocks.Need: around {at.x:0}/{at.z:0}");
        }
    }

    private static bool IsNeeded(RecordBlock block)
    {
        return RuleLog.Decision("HeldBlocks.IsNeeded", Needed.Contains(block.Place) ||
                                                       CellRules.Distance(block.Place, Eye.x, Eye.y, Eye.z) <
                                                       RecordRules.Nearest);
    }

    // the block itself and the 26 around it: nobody comes nearer than 16 m to a floor that is only a mesh
    private static IEnumerable<(int X, int Y, int Z)> Around((int X, int Y, int Z) cell)
    {
        for (int i = 0; i < Cells; i++)
        {
            yield return (cell.X + i % PerRow - 1, cell.Y + i / PerRow % PerRow - 1,
                cell.Z + i / PerRow / PerRow - 1);
        }

        if (RuleLog.Due("HeldBlocks.Around", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HeldBlocks.Around", RuleLog.DetailSeconds, $"HeldBlocks.Around: {cell}");
        }
    }

    private static Vector3 Eye => ZNet.instance.GetReferencePosition();
}
