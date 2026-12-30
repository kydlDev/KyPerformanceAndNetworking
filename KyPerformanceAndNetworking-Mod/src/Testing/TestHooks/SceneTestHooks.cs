// SceneTestHooks.cs - the DrakesTestLab hooks of the scenes: a base, a portal trip, a save, a deposit, many items.

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks of the scenes in the test plan (file 14, section 5). They build and count with the game's
///     own methods. Everything they place carries a mark in its record, so it is found again after a portal trip and
///     after the world was loaded again, when the game has given new numbers to its records.
/// </summary>
internal static class SceneTestHooks
{
    private const float Storey = 2.1f;
    private const float FloorHeight = 2.05f;
    private const int PerStorey = 2;
    private const float AboveGround = 0.5f;
    private const float Spacing = 3f;
    private const float FirstRow = 5f;
    private const float Reach = 80f;
    private const int PerRow = 10;
    private const float FarBeyondAnyHealth = 100000f;

    private static readonly int Mark = "KyPAN.scene".GetStableHashCode();
    private static readonly int Tower = "KyPAN.tower".GetStableHashCode();

    private static readonly AccessTools.FieldRef<List<ItemDrop>> Dropped =
        AccessTools.StaticFieldRefAccess<List<ItemDrop>>(AccessTools.Field(typeof(ItemDrop), "s_instances"));

    private static Vector3 _place;
    private static int _saves;
    private static bool _listens;

    /// Towers in front of the player: a post on the ground, a floor on it, and so on. Returns the number of pieces.
    [TestHook("KyPerformanceAndNetworking.buildBase")]
    private static int BuildBase(int towers, int storeys)
    {
        _place = Player.m_localPlayer.transform.position;
        int built = 0;
        for (int tower = 0; tower < towers; tower++)
        {
            var at = new Vector3(_place.x + InRow(tower, towers, PerRow) * Spacing, 0f,
                _place.z + FirstRow + tower / PerRow * Spacing);
            float ground = ZoneSystem.instance.GetGroundHeight(at);
            for (int storey = 0; storey < storeys; storey++)
            {
                Put("wood_pole2", at, ground + storey * Storey + 1f, storey + 1, tower + 1);
                Put("wood_floor", at, ground + storey * Storey + FloorHeight, storey + 1, tower + 1);
                built += PerStorey;
            }
        }

        ModLog.Info($"SceneTestHooks.BuildBase: {built} piece(s) at {_place}");
        return built;
    }

    /// How many marked pieces stand near the place of the base.
    [TestHook("KyPerformanceAndNetworking.standing")]
    private static int Standing()
    {
        return Marked().Count;
    }

    /// Takes the lowest post of every n-th tower away, as with the hammer. Returns how many.
    [TestHook("KyPerformanceAndNetworking.cutPosts")]
    private static int CutPosts(int every)
    {
        var posts = Marked().Where(piece => piece.name.StartsWith("wood_pole2") && Of(piece).GetInt(Mark) == 1 &&
                                            Of(piece).GetInt(Tower) % every == 0).ToList();
        foreach (Piece post in posts)
        {
            post.GetComponent<WearNTear>().Remove(true);
        }

        ModLog.Info($"SceneTestHooks.CutPosts: {posts.Count} post(s)");
        return posts.Count;
    }

    /// Takes everything of the scenes away. Returns how many pieces.
    [TestHook("KyPerformanceAndNetworking.clearScene")]
    private static int ClearScene()
    {
        List<Piece> pieces = Marked();
        foreach (Piece piece in pieces)
        {
            piece.GetComponent<ZNetView>().ClaimOwnership();
            ZNetScene.instance.Destroy(piece.gameObject);
        }

        ModLog.Info($"SceneTestHooks.ClearScene: {pieces.Count} piece(s)");
        return pieces.Count;
    }

    /// A chest beside the player with one stack of an item. Returns how many it holds.
    [TestHook("KyPerformanceAndNetworking.chestWith")]
    private static int ChestWith(string prefab, int amount)
    {
        _place = Player.m_localPlayer.transform.position;
        Vector3 at = _place + new Vector3(3f, 0f, 3f);
        GameObject chest = Put("piece_chest_wood", at, ZoneSystem.instance.GetGroundHeight(at), 1, 0);
        chest.GetComponent<Container>().GetInventory().AddItem(ZNetScene.instance.GetPrefab(prefab), amount);
        return ChestHolds(prefab);
    }

    /// How many of an item the marked chests hold.
    [TestHook("KyPerformanceAndNetworking.chestHolds")]
    private static int ChestHolds(string prefab)
    {
        string name = NameOf(prefab);
        return Marked().Select(piece => piece.GetComponent<Container>()).Where(chest => chest != null)
            .Sum(chest => chest.GetInventory().GetAllItems().Where(item => item.m_shared.m_name == name)
                .Sum(item => item.m_stack));
    }

    /// Drops single items in a ring around the player, all in one frame. Returns how many exist then, bag and ground.
    [TestHook("KyPerformanceAndNetworking.dropItems")]
    private static int DropItems(string prefab, int count, float radius)
    {
        ItemDrop source = ZNetScene.instance.GetPrefab(prefab).GetComponent<ItemDrop>();
        Vector3 middle = Player.m_localPlayer.transform.position + Vector3.up;
        for (int i = 0; i < count; i++)
        {
            float angle = Mathf.PI * 2f * i / count;
            ItemDrop.ItemData item = source.m_itemData.Clone();
            item.m_dropPrefab = source.gameObject;
            ItemDrop.DropItem(item, 1, middle + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius,
                Quaternion.identity);
        }

        return ItemTotal(prefab);
    }

    /// How many of an item exist in the bag of the player and on the ground.
    [TestHook("KyPerformanceAndNetworking.itemTotal")]
    internal static int ItemTotal(string prefab)
    {
        return InBag(prefab) + OnGround(prefab);
    }

    /// How many of an item the player carries.
    [TestHook("KyPerformanceAndNetworking.inBag")]
    private static int InBag(string prefab)
    {
        string name = NameOf(prefab);
        return Player.m_localPlayer.GetInventory().GetAllItems().Where(item => item.m_shared.m_name == name)
            .Sum(item => item.m_stack);
    }

    /// How many of an item lie on the ground.
    [TestHook("KyPerformanceAndNetworking.onGround")]
    private static int OnGround(string prefab)
    {
        string name = NameOf(prefab);
        return Dropped().Where(drop => drop != null && drop.m_itemData.m_shared.m_name == name)
            .Sum(drop => drop.m_itemData.m_stack);
    }

    /// Hits every part of the nearest deposit in one frame, as mods do that mine a whole vein. Returns the parts hit.
    [TestHook("KyPerformanceAndNetworking.mineAtOnce")]
    private static int MineAtOnce()
    {
        MineRock5 rock = NearestRock();
        Collider[] parts = rock == null ? Array.Empty<Collider>() : rock.GetComponentsInChildren<Collider>();
        foreach (Collider part in parts)
        {
            var hit = new HitData { m_point = part.bounds.center, m_hitCollider = part, m_toolTier = 100 };
            hit.m_damage.m_pickaxe = FarBeyondAnyHealth;
            hit.SetAttacker(Player.m_localPlayer);
            rock.Damage(hit);
        }

        ModLog.Info($"SceneTestHooks.MineAtOnce: {parts.Length} part(s)");
        return parts.Length;
    }

    /// Is there a deposit within reach?
    [TestHook("KyPerformanceAndNetworking.rockIsThere")]
    private static bool RockIsThere()
    {
        return NearestRock() != null;
    }

    /// Creatures of one kind that live near the player.
    [TestHook("KyPerformanceAndNetworking.creatures")]
    private static int Creatures(string prefab)
    {
        return Character.GetAllCharacters().Count(one => one != null && !one.IsDead() && one.name.StartsWith(prefab) &&
                                                         Near(one.transform.position,
                                                             Player.m_localPlayer.transform.position));
    }

    /// Through a portal: to a place that far away from here, or back to the place of the scene with 0 and 0.
    [TestHook("KyPerformanceAndNetworking.portal")]
    private static bool Portal(float dx, float dz)
    {
        Vector3 to = _place + new Vector3(dx, 0f, dz);
        to.y = WorldGenerator.instance.GetHeight(to.x, to.z) + 1f;
        if (dx.Equals(0f) && dz.Equals(0f))
        {
            to.y = _place.y + AboveGround;
        }

        bool goes = Player.m_localPlayer.TeleportTo(to, Quaternion.identity, true);
        ModLog.Info($"SceneTestHooks.Portal: to {to}, returns {goes}");
        return goes;
    }

    /// Is the loading screen of the portal over?
    [TestHook("KyPerformanceAndNetworking.arrived")]
    private static bool Arrived()
    {
        return Player.m_localPlayer != null && !Player.m_localPlayer.IsTeleporting();
    }

    /// Saves the world as the game does it. Returns how many saves were finished before.
    [TestHook("KyPerformanceAndNetworking.save")]
    private static int Save()
    {
        if (!_listens)
        {
            _listens = true;
            ZNet.WorldSaveFinished += () => _saves++;
        }

        int before = _saves;
        ZNet.instance.SaveWorldAndPlayerProfiles();
        return before;
    }

    /// <summary>A new test begins: the saves of the others do not count.</summary>
    internal static void NewTest()
    {
        ModLog.Verbose($"SceneTestHooks.NewTest: {_saves} save(s) before");
        _saves = 0;
    }

    /// How many world saves were finished in this test since the first call of "save".
    [TestHook("KyPerformanceAndNetworking.savesDone")]
    private static int SavesDone()
    {
        return _saves;
    }

    /// Is the last save finished?
    [TestHook("KyPerformanceAndNetworking.saved")]
    private static bool Saved()
    {
        return _saves > 0 && !ZNet.instance.IsSaving();
    }

    /// The features that should work and do not: "none", or their names and reasons.
    [TestHook("KyPerformanceAndNetworking.broken")]
    private static string Broken()
    {
        IReadOnlyList<string> broken = FeatureBook.Broken();
        return broken.Count == 0 ? "none" : string.Join("; ", broken);
    }

    /// The line of one feature: its state and how often it worked, was skipped and was compared with the game.
    [TestHook("KyPerformanceAndNetworking.featureLine")]
    private static string FeatureLine(string id)
    {
        return FeatureBook.Status().FirstOrDefault(line => line.StartsWith($"{id}: ")) ?? $"{id} is unknown";
    }

    /// <summary>
    ///     The place in a row, in steps from the middle. A few things stand in the middle too, not far to the left.
    /// </summary>
    internal static float InRow(int number, int count, int perRow)
    {
        return count < perRow ? number - (count - 1) / 2f : number % perRow - perRow / 2;
    }

    /// <summary>Was this thing placed by a test?</summary>
    internal static bool IsMarked(ZDO record)
    {
        return record.GetInt(Mark) > 0;
    }

    /// <summary>A thing that is no building piece gets the mark as well, so it is found again.</summary>
    internal static GameObject Marked(GameObject thing)
    {
        thing.GetComponent<ZNetView>().GetZDO().Set(Mark, 1);
        return thing;
    }

    /// <summary>One marked piece, placed as the player does it.</summary>
    internal static GameObject Put(string prefab, Vector3 at, float height, int mark, int tower)
    {
        at.y = height;
        GameObject made = Object.Instantiate(ZNetScene.instance.GetPrefab(prefab), at, Quaternion.identity);
        ZDO record = Of(made.GetComponent<Piece>());
        record.Set(Mark, mark);
        record.Set(Tower, tower);
        made.GetComponent<Piece>().SetCreator(Player.m_localPlayer.GetPlayerID(), default);
        // plants have none
        if (made.TryGetComponent(out WearNTear wear))
        {
            wear.OnPlaced();
        }

        return made;
    }

    /// <summary>All marked pieces near the place of the scene.</summary>
    internal static List<Piece> Marked()
    {
        var pieces = new List<Piece>();
        Piece.GetAllPiecesInRadius(_place, Reach, pieces);
        return pieces.Where(piece => Of(piece) != null && Of(piece).GetInt(Mark) > 0).ToList();
    }

    /// <summary>The scene is here, where the player stands.</summary>
    internal static Vector3 PlaceHere()
    {
        _place = Player.m_localPlayer.transform.position;
        return _place;
    }

    private static MineRock5 NearestRock()
    {
        Vector3 here = Player.m_localPlayer.transform.position;
        return Object.FindObjectsByType<MineRock5>(FindObjectsSortMode.None)
            .Where(rock => Near(rock.transform.position, here))
            .OrderBy(rock => Vector3.Distance(rock.transform.position, here)).FirstOrDefault();
    }

    private static bool Near(Vector3 one, Vector3 other)
    {
        return Vector3.Distance(one, other) < Reach;
    }

    private static ZDO Of(Piece piece)
    {
        ZNetView view = piece.GetComponent<ZNetView>();
        return view != null && view.IsValid() ? view.GetZDO() : null;
    }

    private static string NameOf(string prefab)
    {
        return ZNetScene.instance.GetPrefab(prefab).GetComponent<ItemDrop>().m_itemData.m_shared.m_name;
    }
}
