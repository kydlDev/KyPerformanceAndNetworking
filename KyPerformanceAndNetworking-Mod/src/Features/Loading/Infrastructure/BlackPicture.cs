// BlackPicture.cs - Behind a black picture the world is hardly drawn (STR-23).

using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     Behind a black picture the world is hardly drawn (STR-23), so the time goes into making it. The camera stays on,
///     because other mods look for it; it only gets nothing to draw.
/// </summary>
internal static class BlackPicture
{
    private static Camera _camera;
    private static int _before;

    /// <summary>Is a loading screen up that hides everything?</summary>
    internal static bool IsBlack
    {
        get
        {
            CanvasGroup screen = Hud.instance == null ? null : Hud.instance.m_loadingScreen;
            return SpareTime.Loading && screen != null && screen.gameObject.activeInHierarchy && screen.alpha >= 1f;
        }
    }

    internal static void Round(float now)
    {
        bool draw = BlackRules.MustDraw(IsBlack, Time.frameCount);
        if (draw && _camera != null)
        {
            Show();
        }
        else if (!draw && _camera == null)
        {
            Hide();
        }
        else
        {
            // it is as it should be
        }

        if (RuleLog.Due("BlackPicture.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BlackPicture.Round", RuleLog.DetailSeconds, $"BlackPicture.Round: at {now:0}s, " +
                                                                       $"draws={draw}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"BlackPicture.Forget: hidden={_camera != null}");
        Show();
    }

    private static void Hide()
    {
        Camera camera = Utils.GetMainCamera();
        if (camera != null)
        {
            _before = camera.cullingMask;
            camera.cullingMask = 0;
            _camera = camera;
        }

        if (RuleLog.Due("BlackPicture.Hide", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BlackPicture.Hide", RuleLog.DetailSeconds, $"BlackPicture.Hide: camera={camera != null}");
        }
    }

    // only when nobody else has changed it in between
    private static void Show()
    {
        bool ours = _camera != null && _camera.cullingMask == 0;
        if (ours)
        {
            _camera.cullingMask = _before;
        }

        _camera = null;
        if (RuleLog.Due("BlackPicture.Show", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BlackPicture.Show", RuleLog.DetailSeconds, $"BlackPicture.Show: ours={ours}");
        }
    }
}
