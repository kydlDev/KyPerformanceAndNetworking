// MapPack.cs - The map in the character file is packed quicker, and only when it changed (SAV-04).

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Saving.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Saving.Infrastructure;

/// <summary>
///     The map in the character file is packed quicker, and only when it changed (SAV-04). The game writes eight
///     million points one after the other on every save. The bytes are the same; the first pack of a session is always
///     the game's, and ours is only used when it was equal to it.
/// </summary>
internal static class MapPack
{
    private static byte[] _all = Array.Empty<byte>();
    private static int[] _own = Array.Empty<int>();
    private static int[] _others = Array.Empty<int>();
    private static byte[] _pins = Array.Empty<byte>();
    private static byte[] _result;
    private static int _form;

    /// <summary>Was one of our packs equal to the game's in this session?</summary>
    internal static bool Trusted { get; private set; }

    internal static byte[] Pack(Minimap map, BitArray own, BitArray others, List<Minimap.PinData> pins)
    {
        int points = own.Length;
        int numbers = (points + 31) / 32;
        int[] ownBits = new int[numbers];
        int[] otherBits = new int[numbers];
        own.CopyTo(ownBits, 0);
        others.CopyTo(otherBits, 0);
        byte[] tail = PinsOf(pins);
        bool same = _result != null && MapBits.Same(ownBits, _own) && MapBits.Same(otherBits, _others) &&
                    tail.SequenceEqual(_pins);
        if (!same)
        {
            int size = sizeof(int) + Units.Twice * points + tail.Length;
            _all = _all.Length == size ? _all : new byte[size];
            Buffer.BlockCopy(BitConverter.GetBytes(map.m_textureSize), 0, _all, 0, sizeof(int));
            MapBits.Spread(ownBits, points, _all, sizeof(int));
            MapBits.Spread(otherBits, points, _all, sizeof(int) + points);
            Buffer.BlockCopy(tail, 0, _all, sizeof(int) + Units.Twice * points, tail.Length);
            var package = new ZPackage();
            package.Write(_form);
            package.Write(Utils.Compress(_all));
            _result = package.GetArray();
            (_own, _others, _pins) = (ownBits, otherBits, tail);
        }

        QuietSaveFeature.Map.Counter.Count(!same);
        ModLog.Verbose($"MapPack.Pack: same as before={same}, {_result.Length} bytes");
        return _result;
    }

    /// <summary>The game has packed the map itself. Expected outcome: ours is equal to it.</summary>
    internal static void Compare(byte[] game, Minimap map, BitArray own, BitArray others, List<Minimap.PinData> pins)
    {
        // the game's number for the form of the map
        _form = BitConverter.ToInt32(game, 0);
        _result = null;
        bool same = Pack(map, own, others, pins).SequenceEqual(game);
        Trusted = same;
        QuietSaveFeature.Map.Compare(same, $"the map of the character, {game.Length} bytes");
        ModLog.Verbose($"MapPack.Compare: form {_form}, same={same}");
    }

    internal static void Forget()
    {
        ModLog.Verbose($"MapPack.Forget: {_all.Length} bytes");
        _all = Array.Empty<byte>();
        _result = null;
    }

    private static byte[] PinsOf(List<Minimap.PinData> pins)
    {
        var package = new ZPackage();
        var kept = pins.Where(pin => pin.m_save).ToList();
        package.Write(kept.Count);
        foreach (Minimap.PinData pin in kept)
        {
            package.Write(pin.m_name);
            package.Write(pin.m_pos);
            package.Write((int)pin.m_type);
            package.Write(pin.m_checked);
            package.Write(pin.m_ownerID);
            package.Write(pin.m_author.ToString());
        }

        package.Write(ZNet.instance.IsReferencePositionPublic());
        ModLog.Verbose($"MapPack.PinsOf: {kept.Count} pin(s)");
        return package.GetArray();
    }
}
