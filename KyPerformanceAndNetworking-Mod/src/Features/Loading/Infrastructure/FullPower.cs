// FullPower.cs - Behind a loading screen pictures and models go to the graphics card at full speed (STR-23).

using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     Behind a loading screen pictures and models go to the graphics card at full speed (STR-23). In play the engine
///     gives that two milliseconds per frame, and keeps to it when nobody sees the frames. The old values come back
///     with the picture, but only where nobody else has changed them in between.
/// </summary>
internal static class FullPower
{
    private const int Milliseconds = 8;
    private const int Megabytes = 32;
    private static bool _on;
    private static int _timeBefore;
    private static int _roomBefore;

    internal static void Round(float now)
    {
        bool loading = SpareTime.Loading;
        if (loading != _on)
        {
            Set(loading);
        }

        if (RuleLog.Due("FullPower.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FullPower.Round", RuleLog.DetailSeconds, $"FullPower.Round: at {now:0}s, on={_on}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"FullPower.Forget: on={_on}");
        if (_on)
        {
            Set(false);
        }
    }

    private static void Set(bool on)
    {
        if (on)
        {
            _timeBefore = QualitySettings.asyncUploadTimeSlice;
            _roomBefore = QualitySettings.asyncUploadBufferSize;
            QualitySettings.asyncUploadTimeSlice = Mathf.Max(_timeBefore, Milliseconds);
            QualitySettings.asyncUploadBufferSize = Mathf.Max(_roomBefore, Megabytes);
        }
        else
        {
            bool ours = QualitySettings.asyncUploadTimeSlice == Mathf.Max(_timeBefore, Milliseconds);
            QualitySettings.asyncUploadTimeSlice = ours ? _timeBefore : QualitySettings.asyncUploadTimeSlice;
            ours = QualitySettings.asyncUploadBufferSize == Mathf.Max(_roomBefore, Megabytes);
            QualitySettings.asyncUploadBufferSize = ours ? _roomBefore : QualitySettings.asyncUploadBufferSize;
        }

        _on = on;
        LoadingFeature.Power.Counter.Count(on);
        ModLog.Verbose($"FullPower.Set: {QualitySettings.asyncUploadTimeSlice} ms, " +
                       $"{QualitySettings.asyncUploadBufferSize} MB");
    }
}
