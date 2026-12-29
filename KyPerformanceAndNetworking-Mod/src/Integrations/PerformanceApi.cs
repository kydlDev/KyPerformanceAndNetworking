// PerformanceApi.cs - What other mods may ask of this one (FND-05).

using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations;

/// <summary>
///     What other mods may ask of this one (FND-05). Use it with a soft dependency. Names and meanings stay the same as
///     long as <see cref="Version" /> does; new things only raise it.
/// </summary>
public static class PerformanceApi
{
    /// <summary>Rises with everything new in this class.</summary>
    public static int Version => 1;

    /// <summary>
    ///     Leaves every object of this kind to the game: a creature keeps its owner and is never at rest, a piece is
    ///     not joined with others. Call it before a world is loaded, for example when your prefab is registered.
    /// </summary>
    /// <param name="prefabName">The name of the prefab, as the game knows it.</param>
    public static void LeaveAlone(string prefabName)
    {
        bool named = !string.IsNullOrEmpty(prefabName);
        if (named)
        {
            LeftAlone.Add(prefabName.GetStableHashCode());
            ModLog.Info($"Another mod asks to leave {prefabName} to the game.");
        }

        ModLog.Verbose($"PerformanceApi.LeaveAlone: {prefabName}, named={named}");
    }

    /// <summary>Is everything there that belongs around this place, so that a player can stand there?</summary>
    public static bool IsAreaReady(Vector3 place)
    {
        bool ready = ZNetScene.instance != null && ZNetScene.instance.IsAreaReady(place);
        return RuleLog.Decision("PerformanceApi.IsAreaReady", ready);
    }
}
