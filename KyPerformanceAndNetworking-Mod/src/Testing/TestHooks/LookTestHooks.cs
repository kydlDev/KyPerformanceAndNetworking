// LookTestHooks.cs - the DrakesTestLab hooks of signs and of the list of plants the world is made from.

using System.Collections;
using System.IO;
using System.Linq;
using BepInEx;
using KydlCore.Common;
using KyPerformanceAndNetworking.Bootstrap;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>DrakesTestLab hooks of signs and of the list of plants and rocks the world is made from.</summary>
internal static class LookTestHooks
{
    private const int FramesPerPhoto = 3;

    /// Signs in a row away from the player, one every five metres. Returns how many.
    [TestHook("KyPerformanceAndNetworking.signs")]
    private static int Signs(int count)
    {
        Vector3 from = SceneTestHooks.PlaceHere();
        for (int i = 0; i < count; i++)
        {
            Vector3 at = from + new Vector3(0f, 0f, 5f + i * 5f);
            GameObject sign = SceneTestHooks.Put("sign", at, ZoneSystem.instance.GetGroundHeight(at) + 1f, 1, 0);

            // nothing carries it
            sign.GetComponent<WearNTear>().m_noSupportWear = false;
        }

        return count;
    }

    /// How many blocks of buildings are drawn as one now, and how much memory they take.
    [TestHook("KyPerformanceAndNetworking.blocks")]
    private static string Blocks()
    {
        string text = FarBuildings.Text();
        ModLog.Info($"LookTestHooks.Blocks: {text}");
        return text;
    }

    /// A big base comes as before 2026-12-27: all of it as fast as possible, joined with the time that is left.
    [TestHook("KyPerformanceAndNetworking.arriveAsBefore")]
    private static bool ArriveAsBefore(bool before)
    {
        FarBuildings.JoinEarly = !before;
        CreationOrder.AllRings = !before;
        SceneBook.WhileLoading = !before;
        ViewOrder.On = !before;
        CreationPacePatch.Nearest = before ? int.MaxValue : CreationPace.Nearest;
        ModLog.Info($"LookTestHooks.ArriveAsBefore: returns {before}");
        return before;
    }

    /// How what is missing beside the player comes: small parts in every frame, or 12 ms thirty times a second?
    [TestHook("KyPerformanceAndNetworking.restComes")]
    private static string RestComes(bool everyFrame)
    {
        CatchUpPace.On = everyFrame;
        string text = $"every frame={everyFrame}";
        ModLog.Info($"LookTestHooks.RestComes: {text}");
        return text;
    }

    /// Do the large pieces he will see come first behind a loading screen, or only the nearest ones?
    [TestHook("KyPerformanceAndNetworking.firstPicture")]
    private static bool SeenFirst(bool on)
    {
        FirstPicture.On = on;
        ModLog.Info($"LookTestHooks.SeenFirst: returns {on}");
        return on;
    }

    /// No more than so many objects are created, the nearest ones; 0 = all. Returns the number.
    [TestHook("KyPerformanceAndNetworking.mostObjects")]
    private static int MostObjects(int count)
    {
        SceneBook.Most = count > 0 ? count : int.MaxValue;
        ModLog.Info($"LookTestHooks.MostObjects: {SceneBook.Most}, now {ZNetScene.instance.NrOfInstances()}");
        return count;
    }

    /// Far buildings are drawn from their records until their pieces stand there (REN-36). Returns what is on now.
    [TestHook("KyPerformanceAndNetworking.recordBlocks")]
    private static bool RecordBlocksOn(bool on)
    {
        ModLog.Info($"LookTestHooks.RecordBlocksOn: before, {RecordBlocks.Text()}");
        RecordBlocks.Switch(on);
        return RecordBlocks.On;
    }

    /// Far buildings are only a mesh until somebody needs their pieces (REN-36). Returns what is on now.
    [TestHook("KyPerformanceAndNetworking.farMeshes")]
    private static bool FarMeshesOn(bool on)
    {
        HeldBlocks.On = on;
        RecordBlocks.Switch(on);
        ModLog.Info($"LookTestHooks.FarMeshesOn: returns {HeldBlocks.On && RecordBlocks.On}");
        return HeldBlocks.On && RecordBlocks.On;
    }

    /// How many far blocks are drawn from records now. Returns the text.
    [TestHook("KyPerformanceAndNetworking.recordBlocksNow")]
    private static string RecordBlocksNow()
    {
        string text = RecordBlocks.Text();
        ModLog.Info($"LookTestHooks.RecordBlocksNow: {text}");
        return text;
    }

    /// What the player looks at first, or all directions equal. Returns what is on now.
    [TestHook("KyPerformanceAndNetworking.viewFirst")]
    private static bool ViewFirst(bool on)
    {
        ViewOrder.On = on;
        ModLog.Info($"LookTestHooks.ViewFirst: returns {ViewOrder.On}");
        return ViewOrder.On;
    }

    /// Takes a picture of the whole screen into the folder "photos" beside the comparison. Returns the file.
    [TestHook("KyPerformanceAndNetworking.photo")]
    private static string Photo(string name)
    {
        string folder = Path.Combine(Paths.CachePath, Plugin.ModName, "photos");
        Directory.CreateDirectory(folder);
        string file = Path.Combine(folder, $"{name}.png");
        File.Delete(file);
        ScreenCapture.CaptureScreenshot(file);
        return $"photo {name}";
    }

    /// So many pictures one after the other, every third frame: what flickers is different in each. Returns the name.
    [TestHook("KyPerformanceAndNetworking.photos")]
    private static string Photos(string name, int count)
    {
        Player.m_localPlayer.StartCoroutine(Take(name, count));
        return $"{count} photos {name}";
    }

    private static IEnumerator Take(string name, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Photo($"{name}-{i}");
            for (int frame = 0; frame < FramesPerPhoto; frame++)
            {
                yield return null;
            }
        }
    }

    /// How many signs show no text now.
    /// <summary>How many signs have a text that is only partly there.</summary>
    [TestHook("KyPerformanceAndNetworking.signsFading")]
    private static int SignsFading()
    {
        int fading = Object.FindObjectsByType<Sign>(FindObjectsSortMode.None)
            .Count(sign => sign.GetComponentInChildren<CanvasGroup>(true) is { alpha: > 0f and < 1f });
        ModLog.Verbose($"LookTestHooks.SignsFading: {fading}");
        return fading;
    }

    [TestHook("KyPerformanceAndNetworking.signsHidden")]
    private static int SignsHidden()
    {
        return SignTexts.Hidden;
    }

    /// Does the next frame start early now, and how long were the frames of both ways?
    [TestHook("KyPerformanceAndNetworking.earlyFrame")]
    private static string EarlyFrameNow()
    {
        string text = EarlyFrame.Text();
        ModLog.Info($"LookTestHooks.EarlyFrameNow: {text}");
        return text;
    }

    /// Entries that would put two equal plants or rocks on the same spot (FIX-11). Expected in the plain game: none.
    [TestHook("KyPerformanceAndNetworking.doublePlants")]
    private static string DoublePlants()
    {
        var entries = ZoneSystem.instance.m_vegetation.Where(one => one.m_enable && one.m_prefab != null).ToList();
        var equal = entries.GroupBy(one => JsonUtility.ToJson(one)).Where(group => group.Count() > 1)
            .Select(group => $"{group.First().m_prefab.name} x{group.Count()}").ToList();
        var piled = entries.Where(one => one.m_groupSizeMax > 1 && one.m_groupRadius <= 0f)
            .Select(one => one.m_prefab.name).ToList();
        return $"{entries.Count} entries, equal: {(equal.Count == 0 ? "none" : string.Join(", ", equal))}, piled: " +
               $"{(piled.Count == 0 ? "none" : string.Join(", ", piled))}";
    }
}
