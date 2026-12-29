// WorkTimes.cs - How long something took when it was made, and when it was read from the disk (FND-12).

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>
///     How long something took when it was made, and when it was read from the disk (FND-12). A store is only worth its
///     place when reading is faster, and that depends on the PC. Counted from any thread.
/// </summary>
internal sealed class WorkTimes
{
    private readonly object _lock = new();
    private int _made, _read;
    private double _madeMs, _readMs;

    /// <summary>Both numbers: how many, and milliseconds for one of them, 0 without any.</summary>
    internal (int Count, double Ms) Made
    {
        get
        {
            lock (_lock)
            {
                return (_made, _made == 0 ? 0d : _madeMs / _made);
            }
        }
    }

    internal (int Count, double Ms) Read
    {
        get
        {
            lock (_lock)
            {
                return (_read, _read == 0 ? 0d : _readMs / _read);
            }
        }
    }

    internal void Add(bool read, double milliseconds)
    {
        lock (_lock)
        {
            _made += read ? 0 : 1;
            _madeMs += read ? 0d : milliseconds;
            _read += read ? 1 : 0;
            _readMs += read ? milliseconds : 0d;
        }

        if (RuleLog.Take("WorkTimes.Add", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"WorkTimes.Add: read={read}, {milliseconds:0.0} ms");
        }
    }
}
