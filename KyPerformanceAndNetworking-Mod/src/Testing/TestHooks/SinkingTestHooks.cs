// SinkingTestHooks.cs - a flametal spire sinks while the player has no body (FIX-36).

using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

internal static class SinkingTestHooks
{
    /// <summary>
    ///     The game is told that a spire left while there is no player, as between death and coming back. The player is
    ///     taken away for this one call only. Returns "quiet" or the error of the game.
    /// </summary>
    [TestHook("KyPerformanceAndNetworking.sinkWithoutPlayer")]
    private static string SinkWithoutPlayer()
    {
        Player me = Player.m_localPlayer;
        GameObject spire = Object.Instantiate(ZNetScene.instance.GetPrefab("LeviathanLava"),
            me.transform.position + me.transform.forward * 30f, Quaternion.identity);
        string result = "quiet";
        Player.m_localPlayer = null;
        try
        {
            AccessTools.Method(typeof(Leviathan), "RPC_Left")
                .Invoke(spire.GetComponent<Leviathan>(), new object[] { 0L });
        }
        catch (TargetInvocationException error)
        {
            result = error.InnerException?.GetType().Name ?? "error";
        }
        finally
        {
            Player.m_localPlayer = me;
            ZNetScene.instance.Destroy(spire);
        }

        ModLog.Info($"SinkingTestHooks.SinkWithoutPlayer: {result}");
        return result;
    }
}
