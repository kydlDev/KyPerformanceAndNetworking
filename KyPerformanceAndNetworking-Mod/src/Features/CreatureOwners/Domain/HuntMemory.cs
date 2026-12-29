// HuntMemory.cs - Which player each creature hunts, as far as the server knows (OWN-01).

using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.CreatureOwners.Domain;

/// <summary>
///     Which player each creature hunts, as far as the server knows (OWN-01). An owner with the mod says it. For an
///     owner without the mod it is the player who was hit last.
/// </summary>
/// <typeparam name="T">What names a creature.</typeparam>
internal sealed class HuntMemory<T>
{
    /// <summary>What the owner said later than that is not about this fight any more.</summary>
    internal const double ToldSeconds = 5d;

    /// <summary>A creature strikes only every few seconds, so a blow counts longer.</summary>
    internal const double BlowSeconds = 10d;

    private readonly Dictionary<T, (long Hunted, long Owner, double Until, bool Told)> _known = new();

    internal int Count => _known.Count;

    /// <summary>Its owner says whom it hunts.</summary>
    internal void Told(T creature, long player, long owner, double now)
    {
        _known[creature] = (player, owner, now + ToldSeconds, true);
        RuleLog.Decision("HuntMemory.Told", player);
    }

    /// <summary>It hit a player. Expected outcome: false when its owner has just said it better.</summary>
    internal bool Struck(T creature, long player, long owner, double now)
    {
        bool better = _known.TryGetValue(creature, out (long Hunted, long Owner, double Until, bool Told) one) &&
                      one.Told && one.Owner == owner && now < one.Until;
        if (!better)
        {
            _known[creature] = (player, owner, now + BlowSeconds, false);
        }

        return RuleLog.Decision("HuntMemory.Struck", !better);
    }

    /// <summary>
    ///     The player it hunts. Expected outcome: nobody when that is not known, or old, or from an old owner.
    /// </summary>
    internal long Of(T creature, long owner, double now)
    {
        bool known = _known.TryGetValue(creature, out (long Hunted, long Owner, double Until, bool Told) one) &&
                     one.Owner == owner && now < one.Until;
        return RuleLog.Decision("HuntMemory.Of", known ? one.Hunted : HuntedFirst.Nobody);
    }

    /// <summary>Forgets what is too old. Returns how many.</summary>
    internal int Tidy(double now)
    {
        int before = Count;
        var old = _known.Where(one => now >= one.Value.Until).Select(one => one.Key).ToList();
        old.ForEach(creature => _known.Remove(creature));
        return RuleLog.Decision("HuntMemory.Tidy", before - Count);
    }

    internal void Clear()
    {
        RuleLog.Verbose($"HuntMemory.Clear: {_known.Count} known");
        _known.Clear();
    }
}
