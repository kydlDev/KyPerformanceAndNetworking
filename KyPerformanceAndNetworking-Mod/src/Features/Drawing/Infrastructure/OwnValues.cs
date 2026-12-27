// OwnValues.cs - Does a piece with values of its own still look like its kind? (REN-36)

using System.Linq;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Does a piece with values of its own still look like its kind (REN-36)? Building tools give their pieces another
///     health, or make them unbreakable; the game stores that in the record. In a base of 107,000 pieces 78,000 had
///     such values, and none of them changed the look.
/// </summary>
internal static class OwnValues
{
    private static readonly int Any = ZNetView.CustomFieldsStr.GetStableHashCode();
    private static readonly int OfWear = Hash(nameof(WearNTear));
    private static readonly int Health = "WearNTear.m_health".GetStableHashCode();

    // these parts decide where and how large the models are
    private static readonly int[] Changing =
    {
        Hash(nameof(ZNetView)), Hash(nameof(RandomPieceRotation)), Hash(nameof(RandomMaterialValues))
    };

    // other things in place of the models themselves
    private static readonly int[] Models =
    {
        "WearNTear.m_new".GetStableHashCode(), "WearNTear.m_worn".GetStableHashCode(),
        "WearNTear.m_broken".GetStableHashCode(), "WearNTear.m_wet".GetStableHashCode()
    };

    /// <summary>Expected outcome: true when the piece looks like any other of its kind.</summary>
    internal static bool KeepLook(ZDO record)
    {
        bool keep = !record.GetBool(Any) || (!Changing.Any(part => record.GetBool(part)) &&
                                             (!record.GetBool(OfWear) || !Models.Any(one => IsSet(record, one))));
        return RuleLog.Decision("OwnValues.KeepLook", keep);
    }

    /// <summary>The health of a new one: its own, or that of its kind.</summary>
    internal static float FullHealth(ZDO record, float usual)
    {
        bool own = record.GetBool(Any) && record.GetBool(OfWear);
        return RuleLog.Decision("OwnValues.FullHealth", own ? record.GetFloat(Health, usual) : usual);
    }

    private static bool IsSet(ZDO record, int name)
    {
        return RuleLog.Decision("OwnValues.IsSet", record.GetString(name, "").Length > 0);
    }

    private static int Hash(string part)
    {
        return RuleLog.Decision("OwnValues.Hash", (ZNetView.CustomFieldsStr + part).GetStableHashCode());
    }
}
