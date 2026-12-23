// UiText.cs - the mod's player-facing English texts, shared by the game and the Unity preview.

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Ui;

/// <summary>
///     Player-facing text of the mod, English only (user rule: no other languages). Shared by the game (registered in
///     Plugin.Awake through KydlCore.Common.Loc) and the Unity preview (English). Every key starts with
///     "kyperformanceandnetworking_" so it never clashes with another mod.
/// </summary>
internal static class UiText
{
    internal static readonly Dictionary<string, string> En = new()
    {
        { "kyperformanceandnetworking_menu_title", "KyPerformanceAndNetworking" },
        { "kyperformanceandnetworking_menu_footer", "Esc to close" },
        { "kyperformanceandnetworking_tab_example", "Example" },
        { "kyperformanceandnetworking_tab_example_section", "Example" },
        {
            "kyperformanceandnetworking_tab_example_note", "This is the starting tab of the mod in the KY hub (F6). " +
                                              "Replace its content in ExampleTabView."
        },
        { "kyperformanceandnetworking_tab_example_slider", "Example value" }
    };


    /// English text (the Unity preview; the game reads the same table through KydlCore.Common.Loc).
    internal static string English(string key)
    {
        string s;
        return En.TryGetValue(key, out s) ? s : key;
    }
}
