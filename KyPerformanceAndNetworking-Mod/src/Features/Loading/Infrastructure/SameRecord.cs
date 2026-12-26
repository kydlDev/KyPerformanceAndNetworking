// SameRecord.cs - Two records are the same when they are the same object, whatever they stand for (STR-01).

using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     Two records are the same when they are the same object, whatever they stand for (STR-01). The game uses the
///     object of a destroyed record again for another one, and with its own rule a set would not find it any more.
/// </summary>
internal sealed class SameRecord : IEqualityComparer<ZDO>
{
    public bool Equals(ZDO x, ZDO y)
    {
        return RuleLog.Decision("SameRecord.Equals", ReferenceEquals(x, y));
    }

    public int GetHashCode(ZDO obj)
    {
        return RuleLog.Decision("SameRecord.GetHashCode", RuntimeHelpers.GetHashCode(obj));
    }
}
