// MeasureTestHooks.cs - the DrakesTestLab hooks that measure frames, for the comparison with and without the mod.

using System;
using System.Globalization;
using System.IO;
using BepInEx;
using KydlCore.Common;
using KyPerformanceAndNetworking.Bootstrap;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;
using Object = UnityEngine.Object;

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
    private static (bool Auto, uint Rows)? _picture;

    /// Draws the 3D picture with so few rows that the graphics card no longer sets the pace: then the frame time shows
    /// the processor. 0 gives the size from before back. Nothing is saved. Returns the rows.
    [TestHook("KyPerformanceAndNetworking.pictureRows")]
    private static string PictureRows(int rows)
    {
        _picture ??= (UpscaledFrameBuffer.m_autoTargetResolution, UpscaledFrameBuffer.m_targetResolutionVertical);
        UpscaledFrameBuffer.m_autoTargetResolution = rows <= 0 && _picture.Value.Auto;
        UpscaledFrameBuffer.m_targetResolutionVertical = rows > 0 ? (uint)rows : _picture.Value.Rows;
        if (rows <= 0)
        {
            _picture = null;
        }

        ModLog.Info($"MeasureTestHooks.PictureRows: {UpscaledFrameBuffer.m_targetResolutionVertical}, by " +
                    $"itself={UpscaledFrameBuffer.m_autoTargetResolution}");
        return $"rows {rows}";
    }

    /// Begins to measure. The side is "on" or "off".
    [TestHook("KyPerformanceAndNetworking.measureStart")]
    private static string Begin(string scene, string side)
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

        Object.Destroy(_clock);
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
            "{0:yyyy-MM-dd HH:mm:ss},{1},{2},{3},{4:0.000},{5:0.000},{6:0.000},{7}", KyClock.UtcNow.ToLocalTime(),
            scene, side, frames, ms.Usual, ms.Hundredth, ms.Worst, collections);
        string folder = Path.Combine(Paths.CachePath, Plugin.ModName);
        Directory.CreateDirectory(folder);
        File.AppendAllText(Path.Combine(folder, "compare.csv"), line + Environment.NewLine);
        ModLog.Info($"MeasureTestHooks: {line}");
        return line;
    }

    internal sealed class Clock : MonoBehaviour
    {
        private int _collected;
        private float _longest;
        private float _since;
        private string _text = "";

        internal void Start()
        {
            _since = Time.realtimeSinceStartup;
            _collected = GC.CollectionCount(0);
        }

        internal void Update()
        {
            float ms = Time.unscaledDeltaTime * 1000f;
            Times.Add(ms);
            int collected = GC.CollectionCount(0);
            if (ms > _longest)
            {
                _longest = ms;
                _text = $"{ms:0}ms after {Time.realtimeSinceStartup - _since:0.0}s, collections in it " +
                        $"{collected - _collected}";
            }

            _collected = collected;
        }

        internal void OnDestroy()
        {
            ModLog.Info($"MeasureTestHooks: longest frame of {_scene} {_side}: {_text}");
        }
    }
}
