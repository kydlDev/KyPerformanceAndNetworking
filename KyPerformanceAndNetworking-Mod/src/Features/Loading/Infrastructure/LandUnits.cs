// LandUnits.cs - How new land is made (STR-32).

using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>How new land is made (STR-32).</summary>
internal static class LandUnits
{
    private const string OneFrame = "all plants of new land come in one frame";

    /// <summary>STR-32: the plants over several frames; has a switch of its own.</summary>
    internal static FeatureUnit Plants { get; } = FeatureUnits.Make("STR-32", NewLand.Forget,
        new HarmonyPatchPart("STR-32", typeof(LandPlantsPatch), OneFrame, "ZoneSystem.PlaceVegetation"),
        new HarmonyPatchPart("STR-32", typeof(LandBeforePlacesPatch), OneFrame, "ZoneSystem.PlaceLocations"),
        new HarmonyPatchPart("STR-32", typeof(LandBeforeSavePatch), OneFrame, "ZNet.SaveWorld"),
        new ListenerPart("NewLand", () => FeatureBook.Listen(NewLand.Round),
            () => FeatureBook.Quit(NewLand.Round)));
}
