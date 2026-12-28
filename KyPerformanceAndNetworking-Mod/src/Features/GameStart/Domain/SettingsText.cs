// SettingsText.cs - Must a settings file be written, or does it already say all of it? (STR-21)

using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.GameStart.Domain;

/// <summary>Must a settings file be written, or does it already say all of it (STR-21)?</summary>
internal static class SettingsText
{
    private const int Brackets = 2;

    /// <summary>A switch in a settings file, before its mod has started.</summary>
    /// <param name="lines">The file as it is on the disk.</param>
    /// <param name="section">The section without its brackets.</param>
    /// <param name="key">The name of the switch.</param>
    /// <param name="usual">What a new player has; also the answer when the file does not name it.</param>
    internal static bool Choice(IEnumerable<string> lines, string section, string key, bool usual)
    {
        bool inside = false;
        bool choice = usual;
        foreach (string line in lines.Select(line => line.Trim()).Where(line => !line.StartsWith("#")))
        {
            int equals = line.IndexOf('=');
            if (line.StartsWith("["))
            {
                inside = line == $"[{section}]";
            }
            else if (inside && equals > 0 && line.Substring(0, equals).Trim() == key &&
                     bool.TryParse(line.Substring(equals + 1).Trim(), out bool written))
            {
                choice = written;
            }
            else
            {
                // another setting
            }
        }

        return RuleLog.Decision("SettingsText.Choice", choice);
    }

    /// <param name="lines">The file as it is on the disk.</param>
    /// <param name="version">The version of the mod, as the first line tells it; empty when nobody knows.</param>
    /// <param name="settings">Every setting of the mod with its value as text.</param>
    internal static bool SaysAll(IReadOnlyList<string> lines, string version,
        IReadOnlyCollection<(string Section, string Key, string Value)> settings)
    {
        var known = new HashSet<(string, string, string)>();
        string section = string.Empty;
        foreach (string line in lines.Select(line => line.Trim()).Where(line => !line.StartsWith("#")))
        {
            int equals = line.IndexOf('=');
            if (line.StartsWith("[") && line.EndsWith("]"))
            {
                section = line.Substring(1, line.Length - Brackets);
            }
            else if (equals > 0)
            {
                known.Add((section, line.Substring(0, equals).Trim(), line.Substring(equals + 1).Trim()));
            }
            else
            {
                // an empty line
            }
        }

        // another version may explain its settings in other words
        bool sameVersion = version.Length == 0 || (lines.Count > 0 && lines[0].EndsWith(" v" + version));
        int missing = settings.Count(one => !known.Contains((one.Section, one.Key, one.Value.Trim())));
        RuleLog.Verbose($"SettingsText.SaysAll: {settings.Count} settings, {missing} missing, {sameVersion}");
        return sameVersion && missing == 0;
    }
}
