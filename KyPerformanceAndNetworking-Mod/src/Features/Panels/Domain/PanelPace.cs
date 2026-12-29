// PanelPace.cs - A window is filled again when something in it changed, otherwise ten times a second (SIM-24).

namespace KyPerformanceAndNetworking.Features.Panels.Domain;

/// <summary>
///     A window is filled again when something in it changed, otherwise ten times a second (SIM-24). The game fills its
///     windows in every frame, with new texts each time.
/// </summary>
internal sealed class PanelPace
{
    private const int Prime = 397;
    private const int No = 2;

    /// <summary>Fast enough for blinking red numbers, which change three times a second.</summary>
    internal const double Interval = 0.1d;

    private double _filledAt = double.NegativeInfinity;
    private int _key;

    /// <summary>The next look fills the window in any case.</summary>
    internal void Void()
    {
        RuleLog.Verbose($"PanelPace.Void: was filled at {_filledAt:0.0}");
        _filledAt = double.NegativeInfinity;
    }

    /// <param name="key">A number made from everything the window shows at once: selected thing, open page.</param>
    /// <param name="now">Seconds.</param>
    internal bool Due(int key, double now)
    {
        bool due = key != _key || now - _filledAt >= Interval || now < _filledAt;
        if (due)
        {
            _key = key;
            _filledAt = now;
        }

        if (RuleLog.Due("PanelPace.Due", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PanelPace.Due", RuleLog.DetailSeconds, $"PanelPace.Due: key {key}, returns {due}");
        }

        return due;
    }

    /// <summary>One number for two.</summary>
    internal static int Mix(int first, int second)
    {
        int mixed = unchecked((first * Prime) ^ second);
        return RuleLog.Decision("PanelPace.Mix", mixed);
    }

    /// <summary>One number for a number and an answer.</summary>
    internal static int Mix(int first, bool second)
    {
        int number = second ? 1 : No;
        return RuleLog.Decision("PanelPace.Mix", Mix(first, number));
    }
}
