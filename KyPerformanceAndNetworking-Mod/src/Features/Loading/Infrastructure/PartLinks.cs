// PartLinks.cs - Which part of a model points at which other part (STR-24).

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     Which part of a model points at which other part (STR-24): a place knows its dungeon, a door its handle. Read
///     from the fields the engine stores, also of mods, once for each model.
/// </summary>
internal static class PartLinks
{
    // a field in a small class of its own in a list: deeper than that nobody puts parts
    private const int Deepest = 3;

    private static readonly Dictionary<Type, FieldInfo[]> Known = new();

    internal static List<(int From, int To)> Of(IReadOnlyList<Transform> parts, Dictionary<Transform, int> numbers)
    {
        var links = new List<(int From, int To)>();
        for (int i = 0; i < parts.Count; i++)
        {
            foreach (MonoBehaviour script in parts[i].GetComponents<MonoBehaviour>().Where(one => one != null))
            {
                links.AddRange(Targets(script, 0).Select(PartOf)
                    .Where(part => part != null && numbers.ContainsKey(part)).Select(part => (i, numbers[part])));
            }
        }

        return RuleLog.Decision("PartLinks.Of", links);
    }

    private static IEnumerable<Object> Targets(object holder, int depth)
    {
        IEnumerable<object> values = Fields(holder.GetType()).Select(field => field.GetValue(holder));
        return RuleLog.Decision("PartLinks.Targets", values.SelectMany(value => Open(value, depth)).ToList());
    }

    private static IEnumerable<Object> Open(object value, int depth)
    {
        IEnumerable<Object> found = Enumerable.Empty<Object>();
        if (value is Object thing)
        {
            found = new[] { thing };
        }
        else if (value is IList list && depth < Deepest)
        {
            found = list.Cast<object>().SelectMany(one => Open(one, depth + 1)).ToList();
        }
        else if (value != null && depth < Deepest && value.GetType().IsSerializable && !IsPlain(value.GetType()))
        {
            found = Targets(value, depth + 1);
        }
        else
        {
            // a number, a text or nothing
        }

        return RuleLog.Decision("PartLinks.Open", found);
    }

    private static bool IsPlain(Type type)
    {
        return RuleLog.Decision("PartLinks.IsPlain", type.IsPrimitive || type.IsEnum || type == typeof(string) ||
                                                     type.Namespace == nameof(System));
    }

    private static Transform PartOf(Object thing)
    {
        Transform part = thing switch
        {
            GameObject made when made != null => made.transform,
            Component component when component != null => component.transform,
            _ => null
        };
        return RuleLog.Decision("PartLinks.PartOf", part);
    }

    // what the engine stores: public fields, and private ones with its mark
    private static bool IsStored(FieldInfo field)
    {
        return RuleLog.Decision("PartLinks.IsStored", !field.IsStatic && !field.IsNotSerialized &&
                                                      (field.IsPublic ||
                                                       field.IsDefined(typeof(SerializeField), false)));
    }

    private static FieldInfo[] Fields(Type type)
    {
        if (!Known.TryGetValue(type, out FieldInfo[] fields))
        {
            var all = new List<FieldInfo>();
            for (Type at = type; at != null && at != typeof(MonoBehaviour) && at != typeof(object); at = at.BaseType)
            {
                all.AddRange(AccessTools.GetDeclaredFields(at).Where(IsStored)
                    .Where(field => !IsPlain(field.FieldType)));
            }

            fields = all.ToArray();
            Known[type] = fields;
        }

        return RuleLog.Decision("PartLinks.Fields", fields);
    }
}
