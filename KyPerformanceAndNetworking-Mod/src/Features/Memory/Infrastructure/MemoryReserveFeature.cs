// MemoryReserveFeature.cs - A block of memory in reserve, with a switch of its own (SAV-12).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Memory.Infrastructure;

/// <summary>A block of memory in reserve, with a switch of its own (SAV-12).</summary>
internal sealed class MemoryReserveFeature : IFeature
{
    internal const string FeatureId = "memory-reserve";
    private readonly FeatureGroup _group;

    internal MemoryReserveFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.ReserveMemory, Reserve);
        Reserve.EnterWorld = MemoryReserve.Enter;
        ModLog.Verbose($"MemoryReserveFeature: made, id={Id}");
    }

    /// <summary>SAV-12, last part: garbage is collected less often. Off by default.</summary>
    internal static FeatureUnit Reserve { get; } = FeatureUnits.Make("SAV-12b", MemoryReserve.Forget,
        new ListenerPart("MemoryReserve", () => { }, () => { }));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("MemoryReserveFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("MemoryReserveFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("MemoryReserveFeature.Stop", _group.Stop());
    }
}
