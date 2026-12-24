// RecordFields.cs - Reads and writes any value of a record by its kind and name (NET-23).

using System;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>Reads and writes any value of a record by its kind and name (NET-23).</summary>
internal static class RecordFields
{
    internal const byte Float = 0;
    internal const byte Vector = 1;
    internal const byte Rotation = 2;
    internal const byte Int = 3;
    internal const byte Long = 4;
    internal const byte Text = 5;
    internal const byte Bytes = 6;

    private static readonly Func<ZDOID, int, object>[] Readers =
    {
        (id, hash) => Get<float>(ZDOExtraData.GetFloat, id, hash),
        (id, hash) => Get<Vector3>(ZDOExtraData.GetVec3, id, hash),
        (id, hash) => Get<Quaternion>(ZDOExtraData.GetQuaternion, id, hash),
        (id, hash) => Get<int>(ZDOExtraData.GetInt, id, hash),
        (id, hash) => Get<long>(ZDOExtraData.GetLong, id, hash),
        (id, hash) => Get<string>(ZDOExtraData.GetString, id, hash),
        (id, hash) => Get<byte[]>(ZDOExtraData.GetByteArray, id, hash)
    };

    private static readonly Action<ZDO, int, object>[] Writers =
    {
        (record, hash, value) => record.Set(hash, (float)value),
        (record, hash, value) => record.Set(hash, (Vector3)value),
        (record, hash, value) => record.Set(hash, (Quaternion)value),
        (record, hash, value) => record.Set(hash, (int)value),
        (record, hash, value) => record.Set(hash, (long)value),
        (record, hash, value) => record.Set(hash, (string)value),
        (record, hash, value) => record.Set(hash, (byte[])value)
    };

    private static readonly Action<ZPackage, object>[] Packers =
    {
        (package, value) => package.Write((float)value),
        (package, value) => package.Write((Vector3)value),
        (package, value) => package.Write((Quaternion)value),
        (package, value) => package.Write((int)value),
        (package, value) => package.Write((long)value),
        (package, value) => package.Write((string)value),
        (package, value) => package.Write((byte[])value)
    };

    private static readonly Func<ZPackage, object>[] Unpackers =
    {
        package => package.ReadSingle(),
        package => package.ReadVector3(),
        package => package.ReadQuaternion(),
        package => package.ReadInt(),
        package => package.ReadLong(),
        package => package.ReadString(),
        package => package.ReadByteArray()
    };

    /// <summary>Expected outcome: null when the record has no such value.</summary>
    internal static object Read(ZDO record, (byte Kind, int Hash) field)
    {
        return RuleLog.Decision("RecordFields.Read", Readers[field.Kind](record.m_uid, field.Hash));
    }

    internal static void Write(ZDO record, (byte Kind, int Hash) field, object value)
    {
        Writers[field.Kind](record, field.Hash, value);

        if (RuleLog.Due("RecordFields.Write", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordFields.Write", RuleLog.DetailSeconds, $"RecordFields.Write: kind={field.Kind}, " +
                                                                       $"field={field.Hash}");
        }
    }

    internal static void Pack(ZPackage package, (byte Kind, int Hash) field, object value)
    {
        package.Write(field.Kind);
        package.Write(field.Hash);
        Packers[field.Kind](package, value);
        if (RuleLog.Due("RecordFields.Pack", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordFields.Pack", RuleLog.DetailSeconds,
                $"RecordFields.Pack: field {field.Kind}/{field.Hash} = {value}");
        }
    }

    /// <summary>Expected outcome: an error for a kind that does not exist; the caller drops the message.</summary>
    internal static ((byte Kind, int Hash) Field, object Value) Unpack(ZPackage package)
    {
        (byte Kind, int Hash) field = (package.ReadByte(), package.ReadInt());
        object value = Unpackers[field.Kind](package);
        ModLog.Verbose($"RecordFields.Unpack: field {field.Kind}/{field.Hash} = {value}");
        return (field, value);
    }

    private static object Get<T>(Getter<T> getter, ZDOID id, int hash)
    {
        object result = getter(id, hash, out T value) ? value : null;
        return RuleLog.Decision("RecordFields.Get", result);
    }

    private delegate bool Getter<T>(ZDOID id, int hash, out T value);
}
