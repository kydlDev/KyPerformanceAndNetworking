// WeatherUnits.cs - Water, weather, smoke and the pace of the frames.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Water, weather, smoke and the pace of the frames.</summary>
internal static class WeatherUnits
{
    /// <summary>REN-12: reflections only when something changed; belongs to the lighter lights.</summary>
    internal static FeatureUnit Reflections { get; } = FeatureUnits.Make("REN-12", ReflectionPatch.Forget,
        new HarmonyPatchPart("REN-12", typeof(ReflectionPatch), "reflections are drawn every three seconds",
            "ReflectionUpdate.Update"));

    /// <summary>REN-31: water below the ground, and lamps above water; belongs to the lighter lights.</summary>
    internal static FeatureUnit Water { get; } = FeatureUnits.Make("REN-31", LowWater.Forget,
        new ListenerPart("LowWater", () => FeatureBook.Listen(LowWater.Round),
            () => FeatureBook.Quit(LowWater.Round)));

    /// <summary>REN-28: no weather under roofs; has a switch of its own.</summary>
    internal static FeatureUnit DryRooms { get; } = FeatureUnits.Make("REN-28", DryHouses.Forget,
        new ListenerPart("DryHouses", () => FeatureBook.Listen(DryHouses.Round),
            () => FeatureBook.Quit(DryHouses.Round)));

    /// <summary>REN-27: less rain and snow while the player is in a house; has a switch of its own.</summary>
    internal static FeatureUnit RainInHouses { get; } = FeatureUnits.Make("REN-27", HouseRain.Forget,
        new ListenerPart("HouseRain", () => FeatureBook.Listen(HouseRain.Round),
            () => FeatureBook.Quit(HouseRain.Round)));

    /// <summary>REN-34: fewer clouds of storm haze; has a switch of its own.</summary>
    internal static FeatureUnit ThinHaze { get; } = FeatureUnits.Make("REN-34", StormHaze.Forget,
        new ListenerPart("StormHaze", () => FeatureBook.Listen(StormHaze.Round),
            () => FeatureBook.Quit(StormHaze.Round)));

    /// <summary>REN-37: nothing is drawn that the fog hides; has a switch of its own.</summary>
    internal static FeatureUnit BehindFog { get; } = FeatureUnits.Make("REN-37", FogEdge.Forget,
        new ListenerPart("FogEdge", () => FeatureBook.Listen(FogEdge.Round),
            () => FeatureBook.Quit(FogEdge.Round)));

    /// <summary>REN-29: less haze while the player is in a house; has a switch of its own.</summary>
    internal static FeatureUnit HazeInHouses { get; } = FeatureUnits.Make("REN-29", HouseHaze.Forget,
        new HarmonyPatchPart("REN-29", typeof(HouseHazePatch), "the haze of a storm fills rooms", "EnvMan.SetEnv"));

    /// <summary>REN-26: only a share of the smoke is drawn; has a switch of its own.</summary>
    internal static FeatureUnit ThinSmoke { get; } = FeatureUnits.Make("REN-26", SmokeSeenPatch.Forget,
        new HarmonyPatchPart("REN-26", typeof(SmokeSeenPatch), "all smoke is drawn", "Smoke.Awake"));

    /// <summary>REN-13: the next frame starts early; has a switch of its own.</summary>
    internal static FeatureUnit Early { get; } = FeatureUnits.Make("REN-13", EarlyFrame.Forget,
        new ListenerPart("EarlyFrame", () => FeatureBook.Listen(EarlyFrame.Round),
            () => FeatureBook.Quit(EarlyFrame.Round)));

    /// <summary>FND-10: keeps a frame rate; has a switch of its own.</summary>
    internal static FeatureUnit Keeping { get; } = FeatureUnits.Make("FND-10", QualitySteps.Forget,
        new ListenerPart("QualitySteps", () => FeatureBook.Listen(QualitySteps.Round),
            () => FeatureBook.Quit(QualitySteps.Round)));
}
