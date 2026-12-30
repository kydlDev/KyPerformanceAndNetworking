// SettingSections.cs - Where was a setting before the categories were split?

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>Where was a setting before the categories were split? No category holds more than 20 settings.</summary>
internal static class SettingSections
{
    internal static string Before(string section)
    {
        string old = section switch
        {
            "Lights And Fires" or "Weather" or "Drawing Experiments" => "Drawing",
            "General Experiments" => "General",
            _ => null
        };
        return RuleLog.Decision("SettingSections.Before", old);
    }
}
