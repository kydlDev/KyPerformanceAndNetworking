// PlaceModelUnits.cs - How villages, ruins and rooms come (STR-24 to 26).

using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>How villages, ruins and rooms come (STR-24 to 26).</summary>
internal static class PlaceModelUnits
{
    private const string Slow = "the first visit of a new world takes many seconds longer";
    private const string Heavy = "every copy of a place carries unused chests and creatures";

    /// <summary>STR-24 and STR-26: copies without unused parts; has a switch of its own.</summary>
    internal static FeatureUnit Light { get; } = FeatureUnits.Make("STR-24", LightPlaces.Forget,
        new HarmonyPatchPart("STR-24", typeof(PlaceCopyPatch), Heavy, "ZoneSystem.SpawnLocation"),
        new HarmonyPatchPart("STR-24", typeof(RoomCopyPatch), Heavy, "DungeonGenerator.PlaceRoom"),
        new ListenerPart("LightPlaces", () => FeatureBook.Listen(LightPlaces.Round),
            () => FeatureBook.Quit(LightPlaces.Round)));

    /// <summary>STR-39: the places of a new world are found with less work; has a switch of its own.</summary>
    internal static FeatureUnit World { get; } = FeatureUnits.Make("STR-39", WorldPlaces.Forget,
        new HarmonyPatchPart("STR-39", typeof(WorldPlacesPatch), Slow, "ZoneSystem.GenerateLocationsTimeSliced"),
        new HarmonyPatchPart("STR-39", typeof(WorldPlaceKindPatch), Slow, "ZoneSystem.GenerateLocationsTimeSliced"),
        new HarmonyPatchPart("STR-39", typeof(WorldPlaceSpotsPatch), Slow, "ZoneSystem.GenerateLocationsTimeSliced"));

    /// <summary>STR-25: models of places on the way; belongs to the same switch.</summary>
    internal static FeatureUnit Ahead { get; } = FeatureUnits.Make("STR-25", PlacesAhead.Forget,
        new ListenerPart("PlacesAhead", () => FeatureBook.Listen(PlacesAhead.Round),
            () => FeatureBook.Quit(PlacesAhead.Round)));
}
