// Agreement.cs - What can both sides of a connection do? (NET-22)

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     What can both sides of a connection do (NET-22)? Each side tells its abilities by name. Only what both have is
///     used; an unknown name means nothing, so old and new versions of the mod work together.
/// </summary>
internal sealed class Agreement<TPeer>
{
    /// <summary>The form of the messages themselves. A side with another form counts as one without the mod.</summary>
    internal const int Form = 1;

    /// <summary>More names than this are not from us.</summary>
    internal const int MostNames = 64;

    private readonly Dictionary<TPeer, HashSet<string>> _theirs = new();
    private HashSet<string> _own = new();

    internal IReadOnlyCollection<string> Own => _own;

    internal IReadOnlyCollection<TPeer> Known => _theirs.Keys;

    /// <summary>What this side can do now. Expected outcome: true when it is not what the others were told.</summary>
    internal bool OwnIs(IEnumerable<string> abilities)
    {
        var now = new HashSet<string>(abilities);
        bool changed = !now.SetEquals(_own);
        _own = now;
        RuleLog.Verbose($"Agreement.OwnIs: {string.Join(", ", now)}, changed={changed}");
        return changed;
    }

    /// <summary>
    ///     The other side told what it can do. A later message replaces the earlier one. Expected outcome: true when
    ///     nothing was known of it before: then our own word may have come too early for it and is said once more.
    /// </summary>
    internal bool Heard(TPeer peer, int form, IEnumerable<string> abilities)
    {
        bool first = !_theirs.TryGetValue(peer, out HashSet<string> before) || before.Count == 0;
        _theirs[peer] = form == Form ? new HashSet<string>(abilities) : new HashSet<string>();
        bool answer = first && _theirs[peer].Count > 0;
        RuleLog.Verbose($"Agreement.Heard: form {form}, {_theirs[peer].Count} abilities");
        return RuleLog.Decision("Agreement.Heard", answer);
    }

    internal bool Both(TPeer peer, string ability)
    {
        bool result = _own.Contains(ability) && _theirs.TryGetValue(peer, out HashSet<string> theirs) &&
                      theirs.Contains(ability);
        return RuleLog.Decision("Agreement.Both", result);
    }

    internal void Left(TPeer peer)
    {
        bool known = _theirs.Remove(peer);
        RuleLog.Verbose($"Agreement.Left: had the mod={known}");
    }

    internal void Clear()
    {
        RuleLog.Verbose($"Agreement.Clear: {_theirs.Count} known");
        _theirs.Clear();
        _own.Clear();
    }
}
