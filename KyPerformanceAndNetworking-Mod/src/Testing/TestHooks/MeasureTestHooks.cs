// MeasureTestHooks.cs - the DrakesTestLab hooks that measure frames, for the comparison with and without the mod.

using System;
using System.Globalization;
using System.IO;
using BepInEx;
using KydlCore.Common;
using KyPerformanceAndNetworking.Bootstrap;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks that measure frames (test plan, section 6). They have a clock of their own, because the
///     mod's own numbers stop when it is switched off. While they measure, the frame rate has no upper limit: with one,
///     both sides would show the same number.
/// </summary>
internal static class MeasureTestHooks
{
    private static readonly FrameTimes Times = new();
    private static GameObject _clock;
    private static string _scene, _side;
    private static int _collections, _limit, _sync;

    /// Begins to measure. The side is "on" or "off".
    [TestHook("KyPerformanceAndNetworking.measureStart")]
    private static string Start(string scene, string side)
    {
        if (_clock != null)
        {
            Stop();
        }

        _scene = scene;
        _side = side;
        _sync = QualitySettings.vSyncCount;
        _limit = Application.targetFrameRate;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
        Times.Take();
        _collections = GC.CollectionCount(0);
        _clock = new GameObject("KyPAN measure", typeof(Clock));
        return $"measures {scene} {side}";
    }

    /// Ends it, writes one line into the file of the comparison and returns it.
    [TestHook("KyPerformanceAndNetworking.measureStop")]
    private static string Stop()
    {
        if (_clock == null)
        {
            return "nothing was measured";
        }

        UnityEngine.Object.Destroy(_clock);
        _clock = null;
        QualitySettings.vSyncCount = _sync;
        Application.targetFrameRate = _limit;
        (int frames, float usual, float worstHundredth, float worst) = Times.Take();
        int collections = GC.CollectionCount(0) - _collections;
        return Write(_scene, _side, frames, (usual, worstHundredth, worst), collections);
    }

    /// <summary>One line in the file of the comparison.</summary>
    internal static string Write(string scene, string side, int frames, (float Usual, float Hundredth, float Worst) ms,
        int collections)
    {
        string line = string.Format(CultureInfo.InvariantCulture,
            "{0:yyyy-MM-dd HH:mm:ss},{1},{2},{3},{4:0.000},{5:0.000},{6:0.000},{7}", DateTime.Now, scene, side, frames,
            ms.Usual, ms.Hundredth, ms.Worst, collections);
        string folder = Path.Combine(Paths.CachePath, Plugin.ModName);
        Directory.CreateDirectory(folder);
        File.AppendAllText(Path.Combine(folder, "compare.csv"), line + Environment.NewLine);
        ModLog.Info($"MeasureTestHooks: {line}");
        return line;
    }

    private sealed class Clock : MonoBehaviour
    {
        private void Update()
        {
            Times.Add(Time.unscaledDeltaTime * 1000f);
        }
    }
}
