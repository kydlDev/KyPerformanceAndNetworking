// OwnFields.cs - Things with values of their own are read without a search through every field (C09).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     Things with values of their own are read without a search through every field (C09). Building tools store such
///     values. The game makes the name of every field anew for each object; here the names of a kind of part are made
///     once. The values are the same, and they are written in the same order.
/// </summary>
internal static class OwnFields
{
    private static readonly int Any = ZNetView.CustomFieldsStr.GetStableHashCode();
    private static readonly Dictionary<Type, (int Has, List<(FieldInfo Field, int Name)> Fields)> Known = new();
    private static readonly List<MonoBehaviour> Parts = new();

    private static readonly HashSet<Type> Kinds = new()
    {
        typeof(int), typeof(float), typeof(bool), typeof(Vector3), typeof(string), typeof(GameObject), typeof(ItemDrop)
    };

    internal static void Read(ZNetView view)
    {
        ZDO record = view.GetZDO();
        int written = 0;
        if (record.GetBool(Any))
        {
            view.gameObject.GetComponentsInChildren(Parts);
            foreach (MonoBehaviour one in Parts)
            {
                (int has, List<(FieldInfo Field, int Name)> fields) = Of(one.GetType());
                if (record.GetBool(has))
                {
                    written += fields.Count(field => Write(record, one, field.Field, field.Name));
                }
            }

            Parts.Clear();
        }

        KeptFieldsFeature.Fields.Counter.Count(written > 0);
        RuleLog.Decision("OwnFields.Read", written);
    }

    internal static void Forget()
    {
        RuleLog.Verbose($"OwnFields.Forget: {Known.Count} kind(s)");
        Known.Clear();
    }

    private static (int Has, List<(FieldInfo Field, int Name)> Fields) Of(Type type)
    {
        if (!Known.TryGetValue(type, out (int Has, List<(FieldInfo Field, int Name)> Fields) one))
        {
            one = ((ZNetView.CustomFieldsStr + type.Name).GetStableHashCode(),
                type.GetFields(BindingFlags.Instance | BindingFlags.Public)
                    .Where(field => Kinds.Contains(field.FieldType))
                    .Select(field => (field, $"{type.Name}.{field.Name}".GetStableHashCode())).ToList());
            Known[type] = one;
        }

        return RuleLog.Decision("OwnFields.Of", one);
    }

    private static bool IsPlain(Type type)
    {
        return RuleLog.Decision("OwnFields.IsPlain",
            type == typeof(int) || type == typeof(float) || type == typeof(bool) || type == typeof(Vector3));
    }

    // null when the record has no value for it
    private static object Plain(ZDO record, Type type, int name)
    {
        object value = null;
        if (type == typeof(int))
        {
            value = record.GetInt(name, out int number) ? number : null;
        }
        else if (type == typeof(float))
        {
            value = record.GetFloat(name, out float number) ? number : null;
        }
        else if (type == typeof(bool))
        {
            value = record.GetBool(name, out bool yes) ? yes : null;
        }
        else if (type == typeof(Vector3))
        {
            value = record.GetVec3(name, out Vector3 place) ? place : null;
        }
        else
        {
            // a text or the name of something
        }

        return RuleLog.Decision("OwnFields.Plain", value);
    }

    private static bool Write(ZDO record, MonoBehaviour part, FieldInfo field, int name)
    {
        object value = Plain(record, field.FieldType, name);
        if (value == null && !IsPlain(field.FieldType) && record.GetString(name, out string text))
        {
            value = Named(field.FieldType, text);
        }

        if (value != null)
        {
            field.SetValue(part, value);
        }

        return RuleLog.Decision("OwnFields.Write", value != null);
    }

    private static object Named(Type type, string text)
    {
        GameObject prefab = type == typeof(string) ? null : ZNetScene.instance.GetPrefab(text);
        object thing = type == typeof(GameObject) || prefab == null ? prefab : prefab.GetComponent<ItemDrop>();
        object result = type == typeof(string) ? text : thing;

        // a destroyed or missing object of the engine is not null for the language
        return RuleLog.Decision("OwnFields.Named", result is Object one && one == null ? null : result);
    }
}
