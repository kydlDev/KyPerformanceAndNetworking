// FallTestHooks.cs - the DrakesTestLab hook that lets buildings fall as in the game.

using KydlCore.Common;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hook that lets buildings fall as in the game. KyModBenchmark keeps every building of a test world
///     standing, so a test that looks whether something falls, or whether nothing does, would prove nothing. Only what
///     it does in this game is left out, its files stay as they are.
/// </summary>
internal static class FallTestHooks
{
    /// On: what nothing holds falls, also after a new login, until the next test begins. Returns whether that is so:
    /// "as in the game", or "kept standing".
    [TestHook("KyPerformanceAndNetworking.buildingsMayFall")]
    private static string BuildingsMayFall(bool on)
    {
        bool kept = BuildingsFallPatch.Attach();
        BuildingsFallPatch.MayFall = on;
        ModLog.Info($"FallTestHooks.BuildingsMayFall: {on}, somebody keeps them={kept}");
        return on || !kept ? "as in the game" : "kept standing";
    }

    /// <summary>A new test begins: buildings are kept again.</summary>
    internal static void Reset()
    {
        ModLog.Verbose($"FallTestHooks.Reset: may fall was {BuildingsFallPatch.MayFall}");
        BuildingsFallPatch.MayFall = false;
    }
}
