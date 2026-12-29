// MeshSwitch.cs - Far pieces stay a mesh only, where that is allowed (REN-17).

using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Far pieces stay a mesh only, where that is allowed (REN-17). When a guest joins a host, everything becomes real.
///     A hit or another message for a piece that is only a mesh makes its block real; the message waits for it.
/// </summary>
internal static class MeshSwitch
{
    private const float LookSeconds = 1f;
    private static float _next;
    private static bool _on;

    internal static void Round(float now)
    {
        if (now >= _next || now < _next - LookSeconds)
        {
            _next = now + LookSeconds;
            bool may = ZNet.instance != null && MeshRules.MayRun(ZNet.instance.IsDedicated(), ZNet.instance.IsServer(),
                ZNet.instance.GetPeers().Count);
            Set(may);
        }

        if (RuleLog.Due("MeshSwitch.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MeshSwitch.Round", RuleLog.DetailSeconds, $"MeshSwitch.Round: on={_on}");
        }
    }

    internal static void Begin()
    {
        Delivery.Late += Asked;
        ModLog.Verbose($"MeshSwitch.Begin: on={_on}");
    }

    internal static void End()
    {
        Delivery.Late -= Asked;
        Set(false);
        ModLog.Verbose($"MeshSwitch.End: on={_on}");
    }

    internal static void Forget()
    {
        _next = 0f;
        ModLog.Verbose($"MeshSwitch.Forget: on={_on}");
    }

    // first everything becomes real again, or the pieces would stay away
    private static void Set(bool on)
    {
        if (on != _on)
        {
            _on = on;
            if (!on)
            {
                RecordBlocks.All.Where(block => block.State == BlockState.Held).ToList().ForEach(HeldBlocks.Release);
            }

            HeldBlocks.On = on;
            RecordBlocks.Switch(on);
        }

        RuleLog.Decision("MeshSwitch.Set", on);
    }

    // somebody has a message for a thing that does not stand here
    private static void Asked(ZDOID thing)
    {
        ZDO record = ZDOMan.instance.GetZDO(thing);
        bool held = false;
        if (record != null)
        {
            Vector3 at = record.GetPosition();
            held = RecordBlocks.TryFind(CellRules.CellOf(at.x, at.y, at.z), out RecordBlock block) &&
                   block.State == BlockState.Held;
            if (held)
            {
                HeldBlocks.Release(block);
            }
        }

        MeshOnlyFeature.Meshes.Counter.Count(held);
        ModLog.Verbose($"MeshSwitch.Asked: {thing}, only a mesh={held}");
    }
}
