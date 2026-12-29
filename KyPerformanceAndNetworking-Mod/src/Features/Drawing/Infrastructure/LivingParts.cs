// LivingParts.cs - Which parts of a piece move, open, burn or are switched on and off? (REN-01)

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Which parts of a piece move, open, burn or are switched on and off (REN-01)? A chest has a lid, a forge has
///     embers, a stand holds a sword, but the rest of them stands as still as a wall. Everything that a script of the
///     game holds a link to counts as living, with all below it. A piece with a script of another mod stays as it is.
/// </summary>
internal static class LivingParts
{
    // what they link to only changes together with the wear of the piece, and that is noticed
    private static readonly Type[] Still =
    {
        typeof(Piece), typeof(WearNTear), typeof(ZNetView), typeof(MaterialManNotifier), typeof(RandomPieceRotation),
        typeof(RandomMaterialValues)
    };

    private static readonly Dictionary<Type, FieldInfo[]> Links = new();
    private static readonly List<Component> Found = new();

    /// <summary>May still parts of this piece be drawn together with others at all?</summary>
    internal static bool StandsStill(GameObject piece)
    {
        Found.Clear();
        piece.GetComponentsInChildren(true, Found);
        bool result = Found.TrueForAll(IsOfTheGame) &&
                      piece.GetComponent<Animator>() == null &&
                      piece.GetComponent<Animation>() == null;
        result = result && piece.GetComponentInChildren<Rigidbody>(true) == null &&
                 piece.GetComponentInChildren<ZSyncTransform>(true) == null;
        Found.Clear();
        return RuleLog.Decision("LivingParts.StandsStill", result);
    }

    /// <summary>The living places of a piece, each with everything below it.</summary>
    internal static HashSet<Transform> Of(GameObject piece)
    {
        var living = new HashSet<Transform>();
        foreach (MonoBehaviour script in piece.GetComponentsInChildren<MonoBehaviour>(true)
                     .Where(script => script != null && !Still.Contains(script.GetType())))
        {
            foreach (FieldInfo link in LinksOf(script.GetType()))
            {
                Add(living, link.GetValue(script));
            }
        }

        living.UnionWith(piece.GetComponentsInChildren<Animator>(true).Select(one => one.transform));
        living.UnionWith(piece.GetComponentsInChildren<Animation>(true).Select(one => one.transform));

        // nearly every script knows its own piece
        living.Remove(piece.transform);
        if (RuleLog.Due("LivingParts.Of", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LivingParts.Of", RuleLog.DetailSeconds, $"LivingParts.Of: {piece.name}, returns " +
                                                                   $"{living.Count}");
        }

        return living;
    }

    /// <summary>Is this part one of them, or below one?</summary>
    internal static bool Has(HashSet<Transform> living, Transform part)
    {
        Transform at = part;
        while (living.Count > 0 && at != null && !living.Contains(at))
        {
            at = at.parent;
        }

        return RuleLog.Decision("LivingParts.Has", living.Count > 0 && at != null);
    }

    internal static void Forget()
    {
        RuleLog.Verbose($"LivingParts.Forget: {Links.Count} kind(s) of scripts");
        Links.Clear();
        Found.Clear();
    }

    private static bool IsOfTheEngine(Component one)
    {
        string name = one.GetType().Assembly.GetName().Name;
        return RuleLog.Decision("LivingParts.IsOfTheEngine", name.StartsWith("Unity", StringComparison.Ordinal));
    }

    private static bool IsOfTheGame(Component one)
    {
        bool result = one != null && (one is not MonoBehaviour || one.GetType().Assembly == typeof(Piece).Assembly);
        result = result || (one != null && (IsOfTheEngine(one) || PieceParts.IsKnown(one)));
        return RuleLog.Decision("LivingParts.IsOfTheGame", result);
    }

    private static FieldInfo[] LinksOf(Type script)
    {
        if (!Links.TryGetValue(script, out FieldInfo[] links))
        {
            var all = new List<FieldInfo>();
            for (Type type = script; type != null && type != typeof(MonoBehaviour); type = type.BaseType)
            {
                all.AddRange(AccessTools.GetDeclaredFields(type)
                    .Where(field => !field.IsStatic && IsLink(field.FieldType)));
            }

            Links[script] = links = all.ToArray();
        }

        if (RuleLog.Due("LivingParts.LinksOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LivingParts.LinksOf", RuleLog.DetailSeconds, $"LivingParts.LinksOf: {script.Name}, " +
                                                                        $"returns {links.Length}");
        }

        return links;
    }

    private static bool IsLink(Type type)
    {
        Type one = type.IsArray ? type.GetElementType() : type;
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
        {
            one = type.GetGenericArguments()[0];
        }

        bool result = one == typeof(GameObject) || one == typeof(Transform) || typeof(Renderer).IsAssignableFrom(one);
        return RuleLog.Decision("LivingParts.IsLink", result);
    }

    private static void Add(HashSet<Transform> living, object link)
    {
        switch (link)
        {
            case GameObject thing when thing != null:
                living.Add(thing.transform);
                break;
            case Component part when part != null:
                living.Add(part.transform);
                break;
            case IEnumerable many and not Transform:
                foreach (object one in many)
                {
                    Add(living, one);
                }

                break;
            default:
                // a number, a text or something destroyed moves nothing
                break;
        }

        if (RuleLog.Due("LivingParts.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LivingParts.Add", RuleLog.DetailSeconds, $"LivingParts.Add: {living.Count} now");
        }
    }
}
