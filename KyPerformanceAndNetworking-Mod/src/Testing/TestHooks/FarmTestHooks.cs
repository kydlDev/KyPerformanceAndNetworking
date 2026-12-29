// FarmTestHooks.cs - the DrakesTestLab hooks of a farm in a base, run by this PC or by another player.

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks of the farm where the user had 2 to 10 frames a second (2026-12-25): fed loxes and wolves in
///     pens beside a base. This PC runs the animals, or the second player does. Then their steps come in 20 times a
///     second, as from a real player.
/// </summary>
internal static class FarmTestHooks
{
    private const float StepSeconds = 0.05f;
    private const float Circle = 1f;
    private const float GoldenTurn = 2.39996f;
    private const int LoxesPerRow = 8;
    private const float LoxMetres = 4f;
    private const int WolvesPerRow = 5;
    private const float WolfMetres = 3f;
    private const int WolfEvery = 3;
    private const int PerSlot = 20;

    private static readonly Vector3 LoxPen = new(44f, 0f, 10f);
    private static readonly Vector3 WolfPen = new(-38f, 0f, 10f);

    // what fills the chests: one kind for each slot
    private static readonly string[] Goods =
    {
        "Wood", "Stone", "Resin", "Flint", "Coal", "LeatherScraps", "DeerHide", "BoneFragments", "Raspberry", "Bluebe" +
        "rries"
    };

    /// Fed loxes on the right of the base and fed wolves on the left. Returns how many animals.
    [TestHook("KyPerformanceAndNetworking.farmAnimals")]
    private static int FarmAnimals(int loxes, int wolves)
    {
        FarHerdTestHooks.HerdEnds();
        Vector3 from = SceneTestHooks.PlaceHere();
        InPen("Lox", loxes, LoxesPerRow, LoxMetres, from + LoxPen);
        InPen("Wolf", wolves, WolvesPerRow, WolfMetres, from + WolfPen);
        return Feed();
    }

    /// Fed loxes and wolves without a pen, spread all around the base. Returns how many animals.
    [TestHook("KyPerformanceAndNetworking.farmLoose")]
    private static int FarmLoose(int loxes, int wolves)
    {
        FarHerdTestHooks.HerdEnds();
        Vector3 middle = SceneTestHooks.PlaceHere() + new Vector3(0f, 0f, 32f);
        for (int i = 0; i < loxes + wolves; i++)
        {
            float turn = i * GoldenTurn;
            float away = Mathf.Lerp(36f, 60f, (float)i / (loxes + wolves));
            Vector3 at = middle + new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * away;
            at.y = ZoneSystem.instance.GetGroundHeight(at) + FarHerdTestHooks.AboveGround;
            FarHerdTestHooks.AddTame(i % WolfEvery > 1 && i / WolfEvery < wolves ? "Wolf" : "Lox", at);
        }

        return Feed();
    }

    /// Chests with something in every slot, in rows behind the player. Returns how many slots are full.
    [TestHook("KyPerformanceAndNetworking.farmChests")]
    private static int FarmChests(int count)
    {
        Vector3 from = SceneTestHooks.PlaceHere();
        int full = 0;
        for (int i = 0; i < count; i++)
        {
            Vector3 at = from + new Vector3((i % 20 - 9.5f) * 2f, 0f, -26f - i / 20 * 2f);
            GameObject chest = SceneTestHooks.Put("piece_chest_woo" +
                                                  "d", at, ZoneSystem.instance.GetGroundHeight(at), 1, 0);
            Inventory goods = chest.GetComponent<Container>().GetInventory();
            foreach (string one in Goods)
            {
                goods.AddItem(ZNetScene.instance.GetPrefab(one), PerSlot);
            }

            full += goods.NrOfItems();
        }

        return full;
    }

    /// How many animals of the farm are hungry. Hungry ones do not breed.
    [TestHook("KyPerformanceAndNetworking.farmHungry")]
    private static int Hungry()
    {
        return FarHerdTestHooks.Objects().Select(one => one.GetComponent<Tameable>()).Count(one => one.IsHungry());
    }

    /// Steps back, so that the whole farm is in view.
    [TestHook("KyPerformanceAndNetworking.farmView")]
    private static bool View(float metres)
    {
        Vector3 at = Player.m_localPlayer.transform.position + Vector3.back * metres;
        at.y = ZoneSystem.instance.GetGroundHeight(at) + FarHerdTestHooks.AboveGround;
        return Player.m_localPlayer.TeleportTo(at, Quaternion.identity, false);
    }

    /// The second player runs all animals from now on, and they walk in circles. Returns how many.
    [TestHook("KyPerformanceAndNetworking.farmOfOther")]
    private static int FarmOfOther()
    {
        ZDOMan.ZDOPeer other = PeerTestHooks.All().FirstOrDefault();
        if (other == null)
        {
            return 0;
        }

        new GameObject("KyPAN other farmer").AddComponent<OtherFarmer>().Is = other;
        return FarHerdTestHooks.Records().Count;
    }

    /// How many animals of the farm somebody else runs.
    [TestHook("KyPerformanceAndNetworking.farmOwnedByOthers")]
    private static int OwnedByOthers()
    {
        return FarHerdTestHooks.Records().Count(one => one.Record.HasOwner() && !one.Record.IsOwner());
    }

    private static void InPen(string prefab, int count, int perRow, float side, Vector3 first)
    {
        int rows = (count + perRow - 1) / perRow;
        for (int i = 0; i < count; i++)
        {
            Vector3 at = first + new Vector3((i % perRow - (perRow - 1) / 2f) * side, 0f, i / perRow * side);
            at.y = ZoneSystem.instance.GetGroundHeight(at) + FarHerdTestHooks.AboveGround;
            FarHerdTestHooks.AddTame(prefab, at);
        }

        FarHerdTestHooks.PenAround(first, rows, perRow, side);
    }

    // they have eaten so late that they stay fed for the whole test
    private static int Feed()
    {
        long late = ZNet.instance.GetTime().AddDays(1d).Ticks;
        List<(ZDO Record, Vector3 Start)> all = FarHerdTestHooks.Records();
        all.ForEach(one => one.Record.Set(ZDOVars.s_tameLastFeeding, late));
        ModLog.Info($"FarmTestHooks.Feed: {all.Count} animal(s)");
        return all.Count;
    }

    /// <summary>Stands for the PC of the second player. It ends with the herd or when she leaves.</summary>
    internal sealed class OtherFarmer : MonoBehaviour
    {
        private const float LookSeconds = 1f;
        private List<(ZDO Record, Vector3 Start)> _herd = new();
        private float _nextLook;
        private float _wait;

        internal ZDOMan.ZDOPeer Is { get; set; }

        internal void Update()
        {
            if (Time.time >= _nextLook)
            {
                _nextLook = Time.time + LookSeconds;
                _herd = FarHerdTestHooks.Records();
            }

            if (_herd.Count == 0 || !PeerTestHooks.All().Contains(Is))
            {
                Destroy(gameObject);
                return;
            }

            Is.m_peer.m_refPos = _herd[0].Start;
            _wait += Time.deltaTime;
            if (_wait >= StepSeconds)
            {
                _wait = 0f;
                foreach ((ZDO record, Vector3 start) in _herd)
                {
                    if (record.IsValid())
                    {
                        Step(record, start);
                    }
                }
            }
        }

        // what the game does with a message about one animal
        private void Step(ZDO record, Vector3 start)
        {
            if (record.GetOwner() != Is.m_peer.m_uid)
            {
                record.SetOwner(Is.m_peer.m_uid);
            }

            float turn = Time.time / Circle + start.x + start.z;
            var side = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
            Vector3 at = start + side * Circle;
            at.y = ZoneSystem.instance.GetGroundHeight(at);
            record.SetPosition(at);
            var ahead = Vector3.Cross(side, Vector3.up);
            record.SetRotation(Quaternion.LookRotation(ahead));

            // not record.Set: that is a change of the server, and a message from her is none
            ZDOExtraData.Set(record.m_uid, ZDOVars.s_velHash, ahead);
            record.DataRevision++;

            // she knows her own animals, nothing goes back to her
            Is.m_zdos[record.m_uid] =
                new ZDOMan.ZDOPeer.PeerZDOInfo(record.DataRevision, record.OwnerRevision, Time.time);
        }
    }
}
