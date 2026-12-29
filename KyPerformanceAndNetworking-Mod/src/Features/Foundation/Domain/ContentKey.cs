// ContentKey.cs - A name for a content: the same content has the same name (FND-12).

using System.Globalization;

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>
///     A name for a content: the same content has the same name (FND-12). 128 bits, so that two different ones never
///     meet in practice. Nothing about a world or a setting has to be in the name, because everything the result is
///     made of is.
/// </summary>
internal struct ContentKey
{
    private const ulong FirstPrime = 0x9E3779B185EBCA87UL;
    private const ulong SecondPrime = 0xC2B2AE3D27D4EB4FUL;
    private const int FirstTurn = 27;
    private const int SecondTurn = 31;
    private const int Bits = 64;

    internal ulong First { get; private set; }

    internal ulong Second { get; private set; }

    internal void Add(uint number)
    {
        First = Turn(First ^ (number * FirstPrime), FirstTurn) * SecondPrime + FirstPrime;
        Second = Turn(Second + (number ^ SecondPrime), SecondTurn) * FirstPrime + number;
    }

    internal void Add(ContentKey other)
    {
        Add((uint)other.First);
        Add((uint)(other.First >> (Bits / 2)));
        Add((uint)other.Second);
        Add((uint)(other.Second >> (Bits / 2)));
    }

    public override string ToString()
    {
        return First.ToString("x16", CultureInfo.InvariantCulture) + Second.ToString("x1" +
            "6", CultureInfo.InvariantCulture);
    }

    private static ulong Turn(ulong number, int by)
    {
        return (number << by) | (number >> (Bits - by));
    }
}
