// OneWrite.cs - the settings file is written once after all settings are known, not once for each of them.

using System;
using BepInEx.Configuration;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Configuration;

/// <summary>
///     While this lives, a settings file is not written; at the end it is written once, also after an error. BepInEx
///     writes the whole file for every new setting: 118 times at a start, 0.55 s (2026-12-29).
/// </summary>
internal sealed class OneWrite : IDisposable
{
    private readonly ConfigFile _file;
    private readonly bool _usual;
    private bool _over;

    internal OneWrite(ConfigFile file)
    {
        _file = file;
        _usual = file.SaveOnConfigSet;
        file.SaveOnConfigSet = false;
        ModLog.Verbose($"OneWrite: begins, writes at once={_usual}");
    }

    public void Dispose()
    {
        if (!_over)
        {
            _over = true;
            _file.SaveOnConfigSet = _usual;
            if (_usual)
            {
                _file.Save();
            }
        }

        ModLog.Verbose($"OneWrite.Dispose: {_file.Count} setting(s), written={_usual}");
    }
}
