// PatchGroup.cs - The patches of one feature: all of them are attached or none (FND-04).

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Foundation.Execution;

/// <summary>
///     The patches of one feature: all of them are attached or none (FND-04). When one fails, it and those before it
///     are removed again, last one first.
/// </summary>
internal sealed class PatchGroup
{
    private readonly IReadOnlyList<IPatchPart> _parts;
    private int _touched;

    internal PatchGroup(IReadOnlyList<IPatchPart> parts)
    {
        _parts = parts ?? throw new ArgumentNullException(nameof(parts));
        Methods = parts.SelectMany(part => part.Methods).Distinct().ToArray();
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"PatchGroup: parts={parts.Count}, game methods={Methods.Count}");
        }
    }

    /// <summary>Every game method the group patches.</summary>
    internal IReadOnlyList<string> Methods { get; }

    /// <summary>The names of its parts.</summary>
    internal IEnumerable<string> PartNames => _parts.Select(part => part.Name);

    /// <summary>The part that did not attach last time, or null.</summary>
    internal string FailedPart { get; private set; }

    /// <summary>The parts that could not be removed last time.</summary>
    internal IReadOnlyList<string> Stuck { get; private set; } = Array.Empty<string>();

    /// <summary>Expected outcome: true when every part is attached; otherwise none is.</summary>
    internal bool Attach()
    {
        FailedPart = null;
        while (_touched < _parts.Count && FailedPart == null)
        {
            IPatchPart part = _parts[_touched];
            _touched++;
            FailedPart = part.Attach() ? null : part.Name;
        }

        if (FailedPart != null)
        {
            Detach();
        }

        bool attached = FailedPart == null;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"PatchGroup.Attach: returns {attached} - attached={_touched} of {_parts.Count}, " +
                            $"failed={RuleLog.Shown(FailedPart)}");
        }

        return attached;
    }

    /// <summary>Another mod that does the job of one of the parts, or null.</summary>
    internal string FindRival()
    {
        string rival = _parts.Select(part => part.FindRival()).FirstOrDefault(found => found != null);
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"PatchGroup.FindRival: returns {RuleLog.Shown(rival)}");
        }

        return rival;
    }

    /// <summary>
    ///     Removes every part that was tried, last one first; one that cannot be removed does not stop the others.
    ///     Expected outcome: true when nothing is left.
    /// </summary>
    internal bool Detach()
    {
        var stuck = new List<string>();
        int tried = _touched;
        for (; _touched > 0; _touched--)
        {
            IPatchPart part = _parts[_touched - 1];
            if (!part.Detach())
            {
                stuck.Add(part.Name);
            }
        }

        Stuck = stuck;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"PatchGroup.Detach: tried={tried}, stuck={stuck.Count}");
        }

        return stuck.Count == 0;
    }
}
