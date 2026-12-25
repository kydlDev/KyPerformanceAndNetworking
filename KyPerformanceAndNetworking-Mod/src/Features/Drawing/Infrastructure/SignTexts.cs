// SignTexts.cs - The text of far signs is not drawn (REN-14).

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     The text of far signs is not drawn (REN-14). Every sign has a surface of its own for its text, which the engine
///     draws by itself, however small it is.
/// </summary>
internal static class SignTexts
{
    private const float ListSeconds = 4f;
    private const int PerFrame = 40;
    private const double RoundSeconds = 1d;

    private static readonly AccessTools.FieldRef<ZNetScene, Dictionary<ZDO, ZNetView>> All =
        AccessTools.FieldRefAccess<ZNetScene, Dictionary<ZDO, ZNetView>>("m_instances");

    private static readonly List<Canvas> Texts = new();
    private static readonly HashSet<Canvas> Off = new();
    private static readonly TurnPace Pace = new(RoundSeconds, PerFrame);
    private static float _nextList;
    private static int _next;

    /// <summary>How many texts are not drawn now.</summary>
    internal static int Hidden => Off.Count(text => text != null);

    internal static void Round(float now)
    {
        Camera camera = Utils.GetMainCamera();
        if (camera != null && now >= _nextList)
        {
            _nextList = now + ListSeconds;
            Off.RemoveWhere(text => text == null);
            Texts.Clear();
            Texts.AddRange(All(ZNetScene.instance).Values.Where(thing => thing != null)
                .Select(thing => thing.TryGetComponent(out Sign sign) ? sign.m_textWidget : null)
                .Where(text => text != null)

                // not text.canvas: that forgets a surface as soon as it is switched off
                .Select(text => text.GetComponentInParent<Canvas>(true)).Where(canvas => canvas != null));
        }

        int turns = Pace.Turns(Texts.Count, Time.unscaledDeltaTime);
        for (int i = 0; camera != null && i < turns; i++)
        {
            _next = _next + 1 < Texts.Count ? _next + 1 : 0;
            Look(Texts[_next], camera.transform.position);
        }

        DrawingFeature.SignText.Counter.Count(Off.Count > 0);
        if (RuleLog.Due("SignTexts.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SignTexts.Round", RuleLog.DetailSeconds, $"SignTexts.Round: {Texts.Count} sign(s), " +
                                                                    $"{Off.Count} without text");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"SignTexts.Forget: {Off.Count} text(s) come back");
        foreach (Canvas text in Off.Where(text => text != null))
        {
            text.enabled = true;
        }

        Off.Clear();
        Texts.Clear();
        _nextList = 0f;
    }

    private static void Look(Canvas text, Vector3 eye)
    {
        bool here = text != null;
        bool off = here && Off.Contains(text);
        bool goes = here && SignReach.MayGo(off, Vector3.Distance(text.transform.position, eye));
        if (goes && !off && text.enabled)
        {
            text.enabled = false;
            Off.Add(text);
        }
        else if (off && !goes)
        {
            text.enabled = true;
            Off.Remove(text);
        }
        else
        {
            // as it should be
        }

        if (RuleLog.Due("SignTexts.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SignTexts.Look", RuleLog.DetailSeconds, $"SignTexts.Look: here={here}, off={goes}");
        }
    }
}
