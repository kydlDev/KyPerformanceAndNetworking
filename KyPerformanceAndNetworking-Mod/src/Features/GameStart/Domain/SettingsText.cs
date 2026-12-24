// SettingsText.cs - Must a settings file be written, or does it already say all of it? (STR-21)

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.GameStart.Domain;

/// <summary>Must a settings file be written, or does it already say all of it (STR-21)?</summary>
internal static class SettingsText
{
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
                section = line.Substring(1, line.Length - 2);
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
