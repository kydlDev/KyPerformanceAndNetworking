// OwnerMessages.cs - Which messages only the owner of an object acts on, and how long each may wait (OWN-06, OWN-07).

using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     Which messages only the owner of an object acts on, and how long each may wait (OWN-06, OWN-07). Taken from the
///     game 1.0.32: each of them is sent to the owner only, never to everybody, and everybody else ignores it.
/// </summary>
internal static class OwnerMessages
{
    /// <summary>Seconds a request may wait: somebody stands there and waits for the answer.</summary>
    internal const double Request = 1d;

    /// <summary>Seconds a hit or another action may wait.</summary>
    internal const double Action = 3d;

    /// <summary>Seconds an item may wait that has already left the player's inventory.</summary>
    internal const double Item = 30d;

    private static readonly string[] Items =
    {
        "RPC_AddOre", "RPC_AddFuel", "RPC_AddItem", "RPC_AddAmmo"
    };

    private static readonly string[] Actions =
    {
        "RPC_Damage", "Hit", "RPC_Heal", "RPC_Stagger", "RPC_AddStatusEffect", "RPC_Pick", "Pick", "RPC_Extract",
        "RPC_Tap", "RPC_EmptyProcessed", "RPC_RemoveDoneItem", "RPC_SetTamed", "SetAggravated", "AddSaddle",
        "RPC_AddFuelAmount", "RPC_ApplyOperation", "RPC_SpawnBoss"
    };

    private static readonly string[] Requests =
    {
        "RPC_RequestOpen", "RPC_RequestStack", "RPC_RequestTakeAll", "RPC_RequestOwn", "RPC_RequestIncinerate",
        "RPC_RequestStateChange", "RequestControl", "ReleaseControl", "RemoveSaddle", "RPC_DropItem",
        "RPC_DropItemByName", "RPC_DestroyAttachment", "RPC_ToggleOn", "RPC_SetFuelAmount", "RPC_Repair",
        "RPC_Remove", "RPC_SetTag", "RPC_TryEat", "Command", "SetName", "SetOwner", "ToggleEnabled",
        "TogglePermitted", "MapData"
    };

    /// <summary>Every message by name, with the seconds it may wait.</summary>
    internal static IReadOnlyDictionary<string, double> All { get; } = Items.ToDictionary(name => name, _ => Item)
        .Concat(Actions.ToDictionary(name => name, _ => Action))
        .Concat(Requests.ToDictionary(name => name, _ => Request))
        .ToDictionary(pair => pair.Key, pair => pair.Value);

    /// <summary>Does an item get lost with this message?</summary>
    internal static bool CarriesItem(double patience)
    {
        return RuleLog.Decision("OwnerMessages.CarriesItem", patience >= Item);
    }
}
