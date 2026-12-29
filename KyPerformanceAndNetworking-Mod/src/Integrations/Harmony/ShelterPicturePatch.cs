// ShelterPicturePatch.cs - The game wants to draw everything from above, for rain and snow (REN-38).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The game wants to draw everything from above, for rain and snow (REN-38).</summary>
[HarmonyPatch(typeof(DepthCamera), "RenderDepth")]
internal static class ShelterPicturePatch
{
    private static double _at = double.NegativeInfinity;
    private static bool _gone;
    private static Vector3 _place;
    private static int _pieces;

    internal static bool Prefix()
    {
        Player player = Player.m_localPlayer;
        bool run = true;
        if (player != null)
        {
            Vector3 way = player.transform.position - _place;
            int pieces = WearNTear.GetAllInstances().Count;
            double now = Time.realtimeSinceStartupAsDouble;
            run = ShelterPicture.IsNeeded(new Vector2(way.x, way.z).magnitude, Mathf.Abs(way.y),
                _gone || pieces != _pieces, now - _at);
            if (run)
            {
                (_at, _gone, _place, _pieces) = (now, false, player.transform.position, pieces);
            }

            ShelterFeature.Picture.Counter.Count(run);
        }

        if (RuleLog.Due("ShelterPicturePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ShelterPicturePatch", RuleLog.DetailSeconds, $"ShelterPicturePatch: {_pieces} piece(s), " +
                                                                        $"the game's method runs={run}");
        }

        return run;
    }

    internal static void PieceGone(WearNTear piece)
    {
        _gone = true;
        if (RuleLog.Due("ShelterPicturePatch.PieceGone", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ShelterPicturePatch.PieceGone", RuleLog.DetailSeconds,
                $"ShelterPicturePatch.PieceGone: {piece.name}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"ShelterPicturePatch.Forget: last picture at {_place}");
        (_at, _gone, _pieces) = (double.NegativeInfinity, false, 0);
    }
}
