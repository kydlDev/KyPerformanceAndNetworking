// NoiseTestHooks.cs - DrakesTestLab hooks: repeated log lines, equal sounds and the smoke of many fires.

using System.Linq;
using BepInEx.Logging;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.LogLines.Infrastructure;
using UnityEngine;
using Logger = BepInEx.Logging.Logger;
using Object = UnityEngine.Object;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>DrakesTestLab hooks: repeated log lines, equal sounds and the smoke of many fires.</summary>
internal static class NoiseTestHooks
{
    private const float Whole = 100f;

    private static readonly AccessTools.FieldRef<Smoke, float> FadesSince =
        AccessTools.FieldRefAccess<Smoke, float>("m_fadeTimer");

    /// Writes the same warning so many times, as a mod with a fault does. Returns how many of them were left out.
    [TestHook("KyPerformanceAndNetworking.repeatWarning")]
    private static int RepeatWarning(string text, int count)
    {
        ManualLogSource source = Logger.CreateLogSource("KyPAN test");
        for (int i = 0; i < count; i++)
        {
            source.LogWarning($"{text} {i}");
        }

        Logger.Sources.Remove(source);
        int leftOut = RepeatedLog.Lines.TakeNews().Where(one => one.Line.Contains(text)).Sum(one => one.Count);
        ModLog.Info($"NoiseTestHooks.RepeatWarning: {count} written, {leftOut} left out");
        return leftOut;
    }

    /// How many sounds that go on and on play now on objects of this kind.
    [TestHook("KyPerformanceAndNetworking.loopsPlaying")]
    private static int LoopsPlaying(string prefab)
    {
        int count = Object.FindObjectsByType<ZSFX>(FindObjectsSortMode.None).Count(one =>
            one.IsLooping() && one.IsPlaying() && one.transform.root.name.StartsWith(prefab));
        ModLog.Info($"NoiseTestHooks.LoopsPlaying: {prefab}, returns {count}");
        return count;
    }

    /// How many of a hundred puffs of smoke are fading now; 0 without smoke.
    [TestHook("KyPerformanceAndNetworking.smokeFading")]
    private static int SmokeFading()
    {
        Smoke[] all = Smoke.Instances.OfType<Smoke>().ToArray();
        int fading = all.Count(one => FadesSince(one) >= 0f);
        ModLog.Info($"NoiseTestHooks.SmokeFading: {fading} of {all.Length} puff(s)");
        return all.Length == 0 ? 0 : Mathf.RoundToInt(fading * Whole / all.Length);
    }

    /// How many fires of the scene burn now.
    [TestHook("KyPerformanceAndNetworking.firesBurning")]
    private static int FiresBurning()
    {
        return SceneTestHooks.Marked().Select(piece => piece.GetComponent<Fireplace>())
            .Count(fire => fire != null && fire.IsBurning());
    }
}
