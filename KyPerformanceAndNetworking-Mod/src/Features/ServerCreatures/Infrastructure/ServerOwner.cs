// ServerOwner.cs - The server takes calm creatures and gives them away when they hunt somebody (OWN-14, OWN-15).

// kydl:read-only-observer - it changes who runs a creature; the game moves it the same way there.

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.CreatureOwners.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.ServerCreatures.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.ServerCreatures.Infrastructure;

/// <summary>
///     The server takes calm creatures and gives them away when they hunt somebody (OWN-14, OWN-15). A fight belongs to
///     the player who is hunted, so his blows and parries have no way to go.
/// </summary>
internal static class ServerOwner
{
    private const int MostPerPass = 10;
    private static readonly HashSet<ZDOID> Ours = new();
    private static readonly Dictionary<ZDOID, double> Given = new();
    private static readonly HashSet<Vector3> Places = new();
    private static int _frame = -1;

    /// <summary>How many creatures the server runs.</summary>
    internal static int Count => Ours.Count;

    /// <summary>
    ///     Does the server run the creature at this place? The game asks with a place only, before it gives a thing to
    ///     a player.
    /// </summary>
    internal static bool RunsAt(Vector3 place)
    {
        if (_frame != Time.frameCount)
        {
            _frame = Time.frameCount;
            Places.Clear();
            Places.UnionWith(Ours.Select(id => ZDOMan.instance.GetZDO(id)).Where(one => one != null && one.IsOwner())
                .Select(one => one.GetPosition()));
        }

        return RuleLog.Decision("ServerOwner.RunsAt", Places.Contains(place));
    }

    /// <summary>Once a second: takes the calm ones, gives away the hunters.</summary>
    internal static void Pass(List<ZDO> creatures)
    {
        double now = Time.realtimeSinceStartupAsDouble;
        int taken = 0;
        Ours.RemoveWhere(id => ZDOMan.instance.GetZDO(id)?.IsOwner() != true);
        foreach (ZDO creature in creatures)
        {
            if (creature.IsOwner())
            {
                Ours.Add(creature.m_uid);
                GiveToHunted(creature, now);
            }
            else if (taken < MostPerPass && Wants(creature, now))
            {
                Take(creature);
                taken++;
            }
            else
            {
                // it stays with its player
            }
        }

        RuleLog.Verbose($"ServerOwner.Pass: {taken} taken, {Ours.Count} of {creatures.Count} run here");
    }

    /// <summary>The nearest player gets each of ours; nobody near = it waits for one, as in the game.</summary>
    internal static void GiveAllBack()
    {
        int before = Ours.Count;
        foreach (ZDO creature in Ours.Select(id => ZDOMan.instance?.GetZDO(id)).Where(one => one != null).ToList())
        {
            ZNetPeer peer = ZNet.instance.GetPeers()
                .Where(one => one.IsReady() && ZNetScene.InActiveArea(creature.GetPosition(), one.m_refPos))
                .OrderBy(one => Vector3.Distance(one.m_refPos, creature.GetPosition())).FirstOrDefault();
            if (creature.IsOwner())
            {
                creature.SetOwner(peer?.m_uid ?? 0L);
            }
        }

        Ours.Clear();
        Places.Clear();
        ModLog.Verbose($"ServerOwner.GiveAllBack: {before} creature(s)");
    }

    internal static void Forget()
    {
        ModLog.Verbose($"ServerOwner.Forget: {Ours.Count} run here, {Given.Count} given");
        if (ZNet.instance != null && ZDOMan.instance != null)
        {
            GiveAllBack();
        }

        Ours.Clear();
        Given.Clear();
        Places.Clear();
    }

    private static bool Wants(ZDO creature, double now)
    {
        bool calm = !creature.GetBool(ZDOVars.s_alert) && !creature.GetBool(ZDOVars.s_haveTargetHash);
        double since = Given.TryGetValue(creature.m_uid, out double at) ? now - at : double.MaxValue;
        return RuleLog.Decision("ServerOwner.Wants", ServerRules.Takes(calm, ServerScene.IsReady(creature), since));
    }

    // no camera sees it here, and the engine stops figures that nobody sees: then no blow would ever land
    private static void Take(ZDO creature)
    {
        GameObject body = ZNetScene.instance.FindInstance(creature.m_uid);
        foreach (Animator one in body.GetComponentsInChildren<Animator>(true))
        {
            one.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        long before = creature.GetOwner();
        creature.SetOwner(ZDOMan.GetSessionID());
        Ours.Add(creature.m_uid);
        ServerCreaturesFeature.Runs.Counter.Count(true);
        ModLog.Verbose($"ServerOwner.Take: {body.name} from {before}");
    }

    private static void GiveToHunted(ZDO creature, double now)
    {
        GameObject body = ZNetScene.instance.FindInstance(creature.m_uid);
        BaseAI mind = body == null ? null : body.GetComponent<BaseAI>();
        Player hunted = mind == null ? null : mind.GetTargetCreature() as Player;
        long to = hunted == null ? 0L : hunted.GetZDOID().UserID;
        bool gives = to != 0L && ZNet.instance.GetPeer(to) != null && Give(creature, body, to);
        if (gives)
        {
            Given[creature.m_uid] = now;
            Ours.Remove(creature.m_uid);
            ModLog.Verbose($"ServerOwner.GiveToHunted: {body.name} to {to}");
        }

        RuleLog.Decision("ServerOwner.GiveToHunted", gives);
    }

    // with the steps of OWN-04 the new owner also hears what it knows about the fight
    private static bool Give(ZDO creature, GameObject body, long to)
    {
        bool gives;
        if (LifecycleRules.IsAttached(CreatureOwnersFeature.Moves.State))
        {
            gives = HandOver.Begin(creature, to, false);
        }
        else
        {
            Character figure = body.GetComponent<Character>();
            gives = !figure.InAttack() && !figure.IsDead();
            creature.SetOwner(gives ? to : creature.GetOwner());
        }

        return RuleLog.Decision("ServerOwner.Give", gives);
    }
}
