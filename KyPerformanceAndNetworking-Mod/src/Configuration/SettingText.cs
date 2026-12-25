// SettingText.cs - How the text of a setting is built: what it does, its benefits, and its side effects (D-020).

using BepInEx.Configuration;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Configuration;

/// <summary>
///     How the text of a setting is built (D-020): what it does, its benefits, and for a change of the gameplay also
///     its side effects. Each on a line of its own, in the file and in the menus.
/// </summary>
internal static class SettingText
{
    /// <summary>The checkbox above [Gameplay changes]; while it is off nothing in the category works.</summary>
    internal const string Understood = "I Understand That These Changes Affect Gameplay";

    private const string Needs = "Does nothing while \"" + Understood + "\" is off.";

    internal static string Of(string what, string benefits)
    {
        if (RuleLog.Due("SettingText.Of", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SettingText.Of", RuleLog.DetailSeconds, $"SettingText.Of: {benefits.Length} characters of " +
                                                                   $"benefits for: {what}");
        }

        return $"{what}\nBenefits: {benefits}";
    }

    /// <summary>
    ///     A change the server decides: an admin or the host switches it, and it counts for everybody. Expected
    ///     outcome: a text with benefits and side effects, marked for admins only.
    /// </summary>
    internal static ConfigDescription ServerChange(string what, string benefits, string sideEffects)
    {
        ModLog.Verbose($"SettingText.ServerChange: {sideEffects.Length} characters of side effects");
        return ServerNumber(what, benefits, sideEffects, null);
    }

    /// <summary>A number the server decides, in a range or without one.</summary>
    internal static ConfigDescription ServerNumber(string what, string benefits, string sideEffects,
        AcceptableValueBase range)
    {
        var description = new ConfigDescription(
            $"{Of(what, benefits)}\nSide effects: {sideEffects}\nWho decides: an admin or the host, for everybody on " +
            $"the server. Does nothing on a server without this mod. {Needs}",
            range, new ConfigurationManagerAttributes { IsAdminOnly = true });
        ModLog.Verbose($"SettingText.ServerNumber: returns {description.Description.Length} letters");
        return description;
    }

    /// <summary>A change on this PC only. Expected outcome: a text with benefits and side effects.</summary>
    internal static string OwnChange(string what, string benefits, string sideEffects)
    {
        if (RuleLog.Due("SettingText.OwnChange", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SettingText.OwnChange", RuleLog.DetailSeconds, $"SettingText.OwnChange: " +
                                                                          $"{sideEffects.Length} characters of side " +
                                                                          $"effects for: {what}");
        }

        return $"{Of(what, benefits)}\nSide effects: {sideEffects}\nWho decides: every player for his own PC. {Needs}";
    }
}
