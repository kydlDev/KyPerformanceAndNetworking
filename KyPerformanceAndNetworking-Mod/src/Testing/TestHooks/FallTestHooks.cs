// FallTestHooks.cs - the DrakesTestLab hook that lets buildings fall as in the game.

using System;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hook that lets buildings fall as in the game. KyModBenchmark keeps every building of a test world
///     standing, so a test that looks whether something falls, or whether nothing does, would prove nothing. Its own
///     command "holdup" switches that off. This mod has no reference to it, so the call goes by name.
/// </summary>
internal static class FallTestHooks
{
    private const string Api = "KyModBenchmark.Api";
    private const string AsInTheGame = "as in the game";

    /// On: what nothing holds falls, also after a new login, until the next test begins. Returns "as in the game",
    /// "kept standing", or why it could not be switched.
    [TestHook("KyPerformanceAndNetworking.buildingsMayFall")]
    private static string BuildingsMayFall(bool on)
    {
        Type api = AccessTools.TypeByName(Api);
        string result = AsInTheGame;
        if (api != null)
        {
            MethodInfo holdUp = AccessTools.Method(api, "HoldUp", new[] { typeof(string) });
            object reply = holdUp?.Invoke(null, new object[] { on ? "off" : "on" });
            bool done = reply != null && true.Equals(AccessTools.Property(reply.GetType(), "IsDone").GetValue(reply));
            string kept = on ? AsInTheGame : "kept standing";
            result = done ? kept : $"not switched: {Message(reply)}";
        }

        ModLog.Info($"FallTestHooks.BuildingsMayFall: {on}, KyModBenchmark={api != null}, returns {result}");
        return result;
    }

    /// <summary>A new test begins: buildings are kept again.</summary>
    internal static void Reset()
    {
        ModLog.Verbose($"FallTestHooks.Reset: {BuildingsMayFall(false)}");
    }

    private static string Message(object reply)
    {
        object text = reply == null ? null : AccessTools.Property(reply.GetType(), "Message").GetValue(reply);
        return RuleLog.Decision("FallTestHooks.Message", text as string ?? "no such command");
    }
}
