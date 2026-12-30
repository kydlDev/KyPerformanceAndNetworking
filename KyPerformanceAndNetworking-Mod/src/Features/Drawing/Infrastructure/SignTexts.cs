// SignTexts.cs - The text of far signs is not drawn (REN-14).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     The text of far signs is not drawn and fades in on the way to them (REN-14). Every sign has a surface of its own
///     for its text, which the engine draws by itself, however small it is.
/// </summary>
internal static class SignTexts
{
    private const float ListSeconds = 4f;
    private const int PerFrame = 40;
    private const double RoundSeconds = 0.25d;

    private static readonly List<Canvas> Texts = new();
    private static readonly HashSet<Canvas> Off = new();
    private static readonly TurnPace Pace = new(RoundSeconds, PerFrame);

    private static readonly KindWalk Signs = new("signs", thing => thing.TryGetComponent(out Sign _), Add);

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
            Texts.RemoveAll(text => text == null);
        }

        if (camera != null)
        {
            Signs.Round(now);
        }

        int turns = Pace.Turns(Texts.Count, Time.unscaledDeltaTime);
        for (int i = 0; camera != null && i < turns; i++)
        {
            _next = _next + 1 < Texts.Count ? _next + 1 : 0;
            Look(Texts[_next], camera.transform.position);
        }

        SceneryUnits.SignText.Counter.Count(Off.Count > 0);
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

        foreach (Canvas text in Texts.Where(text => text != null))
        {
            Fade(text, 1f);
        }

        Off.Clear();
        Texts.Clear();
        Signs.Forget();
        _nextList = 0f;
    }

    /// <summary>A surface that was never faded gets no part for it while its text is fully there.</summary>
    private static void Fade(Canvas text, float strength)
    {
        bool has = text.TryGetComponent(out CanvasGroup group);
        if (!has && strength < 1f)
        {
            group = text.gameObject.AddComponent<CanvasGroup>();
            has = true;
        }

        if (has)
        {
            group.alpha = strength;
        }

        if (RuleLog.Due("SignTexts.Fade", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SignTexts.Fade", RuleLog.DetailSeconds, $"SignTexts.Fade: strength={strength:0.00}");
        }
    }

    private static void Add(ZNetView thing)
    {
        // not text.canvas: that forgets a surface as soon as it is switched off
        Canvas canvas = thing.TryGetComponent(out Sign sign) && sign.m_textWidget != null
            ? sign.m_textWidget.GetComponentInParent<Canvas>(true)
            : null;
        if (canvas != null)
        {
            Texts.Add(canvas);
        }

        if (RuleLog.Due("SignTexts.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SignTexts.Add", RuleLog.DetailSeconds, $"SignTexts.Add: has a text={canvas != null}");
        }
    }

    private static void Look(Canvas text, Vector3 eye)
    {
        bool here = text != null;
        float strength = here ? SignReach.Strength(Vector3.Distance(text.transform.position, eye)) : 0f;
        bool goes = here && strength <= 0f;
        bool off = here && Off.Contains(text);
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

        if (here && !goes)
        {
            Fade(text, strength);
        }

        if (RuleLog.Due("SignTexts.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SignTexts.Look", RuleLog.DetailSeconds, $"SignTexts.Look: here={here}, off={goes}");
        }
    }
}
