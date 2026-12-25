// ShieldCasters.cs - Remembers who cast a magic shield and gives him the skill when it breaks (FIX-21).
// kydl:read-only-observer

using System.Runtime.CompilerServices;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Gameplay.Domain;

namespace KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

/// <summary>
///     Remembers who cast a magic shield and gives him the skill when it breaks (FIX-21). The shield lives on the PC of
///     the one who wears it, so the caster is told with a message. The game passes over a message it does not know.
/// </summary>
internal static class ShieldCasters
{
    private const string Message = "KyPAN_ShieldBroke";

    private static ConditionalWeakTable<SE_Shield, Caster> _casters = new();
    private static ZRoutedRpc _registered;

    /// <summary>The world is there: this PC can be told that a shield of its player broke.</summary>
    internal static void Begin()
    {
        bool first = _registered != ZRoutedRpc.instance;
        ModLog.Verbose($"ShieldCasters.Begin: registers={first}");
        if (first)
        {
            _registered = ZRoutedRpc.instance;
            _registered.Register<int>(Message, Broke);
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"ShieldCasters.Forget: was registered={_registered != null}");
        _casters = new ConditionalWeakTable<SE_Shield, Caster>();
    }

    internal static void Cast(SE_Shield shield, Character caster)
    {
        Caster note = _casters.GetOrCreateValue(shield);
        note.Pc = caster is Player player ? player.GetOwner() : 0L;
        ModLog.Verbose($"ShieldCasters.Cast: {shield.name} by {caster.m_name}, PC {note.Pc}");
    }

    /// <summary>Expected outcome: true when the caster was told, so the one who wears it gets nothing.</summary>
    internal static bool Tell(SE_Shield shield)
    {
        long caster = _casters.TryGetValue(shield, out Caster note) ? note.Pc : 0L;
        bool tells = ShieldRules.Skill(caster, ZDOMan.GetSessionID()) == SkillGoesTo.Caster;
        if (tells)
        {
            ZRoutedRpc.instance.InvokeRoutedRPC(caster, Message, shield.NameHash());
        }

        ModLog.Verbose($"ShieldCasters.Tell: {shield.name}, returns {tells}");
        return tells;
    }

    // the amount comes from this PC's own game data and not from the message
    private static void Broke(long sender, int effect)
    {
        var shield = ObjectDB.instance.GetStatusEffect(effect) as SE_Shield;
        bool counts = shield != null && Player.m_localPlayer != null &&
                      LifecycleRules.IsAttached(GameplayFeature.Shields.State);
        if (counts)
        {
            Player.m_localPlayer.RaiseSkill(shield.m_levelUpSkillOnBreak, shield.m_levelUpSkillFactor);
        }

        ModLog.Verbose($"ShieldCasters.Broke: from {sender}, effect {effect}, counts={counts}");
    }

    private sealed class Caster
    {
        internal long Pc;
    }
}
