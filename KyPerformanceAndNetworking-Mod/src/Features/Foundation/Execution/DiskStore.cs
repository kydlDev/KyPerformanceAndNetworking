// DiskStore.cs - Finished work in files of the loader's cache folder (FND-12).

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Foundation.Execution;

/// <summary>
///     Finished work in files of the loader's cache folder (FND-12), never beside a saved world. Deleting the folder at
///     any time is safe. One thread writes: first beside the place, then it swaps, so a file is whole or not there. Two
///     games on one PC may use the same folder.
/// </summary>
internal sealed class DiskStore : IByteStore, IDisposable
{
    private const string Ending = ".kyb";
    private const string Unfinished = ".tmp";

    // megabytes that may wait for a slow disk
    private const long MostWaiting = 64L * 1024L * 1024L;

    private readonly Func<DateTime> _clock;
    private readonly string _folder;
    private readonly HashSet<string> _known = new();
    private readonly long _most;
    private readonly Queue<(string Key, byte[] Content)> _queue = new();
    private readonly Thread _writer;
    private long _bytes;
    private bool _ends;
    private long _waiting;

    /// <param name="folder">Only for this store.</param>
    /// <param name="most">Bytes of all files together.</param>
    /// <param name="clock">The time now; what was read last is thrown away last.</param>
    internal DiskStore(string folder, long most, Func<DateTime> clock)
    {
        _clock = clock;
        _folder = folder;
        _most = most;
        _writer = new Thread(Work) { Name = "KyPAN files", IsBackground = true, Priority = ThreadPriority.BelowNormal };
        _writer.Start();
        RuleLog.Verbose($"DiskStore: at most {most} bytes");
    }

    public byte[] Read(string key)
    {
        string path = PathOf(key);
        byte[] content = null;
        try
        {
            if (File.Exists(path))
            {
                content = StoredBytes.Open(File.ReadAllBytes(path));
                if (content == null)
                {
                    File.Delete(path);
                }
                else
                {
                    File.SetLastWriteTimeUtc(path, _clock());
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ThreadNotes.Warn($"DiskStore.Read: made again - {ex.GetType().FullName}: {ex.Message}");
        }

        if (RuleLog.Take("DiskStore.Read", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"DiskStore.Read: {key}, returns {content?.Length ?? -1} byte(s)");
        }

        return content;
    }

    public void Write(string key, byte[] content)
    {
        bool takes;
        lock (_queue)
        {
            takes = !_ends && _waiting + content.Length <= MostWaiting && _known.Add(key);
            if (takes)
            {
                _waiting += content.Length;
                _queue.Enqueue((key, content));
                Monitor.PulseAll(_queue);
            }
        }

        if (RuleLog.Take("DiskStore.Write", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"DiskStore.Write: {key}, {content.Length} byte(s), takes={takes}");
        }
    }

    /// <summary>What waits is still written; after two seconds the game does not wait any longer.</summary>
    public void Dispose()
    {
        lock (_queue)
        {
            _ends = true;
            Monitor.PulseAll(_queue);
        }

        bool ended = _writer.Join(TimeSpan.FromSeconds(2d));
        RuleLog.Verbose($"DiskStore.Dispose: ended={ended}");
    }

    private void Work()
    {
        try
        {
            Directory.CreateDirectory(_folder);
            Tidy();
            while (TryNext(out (string Key, byte[] Content) next))
            {
                Put(next.Key, next.Content);
            }
        }
        catch (Exception ex)
        {
            ThreadNotes.Warn($"DiskStore.Work: nothing more is stored - {ex.GetType().FullName}: {ex.Message}");
        }

        if (RuleLog.Take("DiskStore.Work", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"DiskStore.Work: ends with {_bytes} byte(s)");
        }
    }

    private bool TryNext(out (string Key, byte[] Content) next)
    {
        lock (_queue)
        {
            while (_queue.Count == 0 && !_ends)
            {
                Monitor.Wait(_queue);
            }

            next = _queue.Count > 0 ? _queue.Dequeue() : default;
            _waiting -= next.Content?.Length ?? 0;
            return next.Key != null;
        }
    }

    private void Put(string key, byte[] content)
    {
        string path = PathOf(key);
        string beside = path + Unfinished;
        try
        {
            using (FileStream file = File.Create(beside))
            {
                file.Write(StoredBytes.HeadOf(content), 0, StoredBytes.Head);
                file.Write(content, 0, content.Length);
            }

            if (File.Exists(path))
            {
                File.Delete(path);
            }

            File.Move(beside, path);
            _bytes += content.Length;
            if (_bytes > _most)
            {
                Tidy();
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ThreadNotes.Warn($"DiskStore.Put: not stored - {ex.GetType().FullName}: {ex.Message}");
        }

        if (RuleLog.Take("DiskStore.Put", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"DiskStore.Put: {key}, {content.Length} byte(s)");
        }
    }

    // down to three quarters, so that it does not happen again with the next file
    private void Tidy()
    {
        FileInfo[] files = new DirectoryInfo(_folder).GetFiles("*" + Ending);
        long all = files.Sum(file => file.Length);
        List<string> surplus = all > _most
            ? StoreRules.Surplus(files.Select(file => (file.FullName, file.Length, file.LastWriteTimeUtc)),
                _most / 4 * 3)
            : new List<string>();
        foreach (string name in surplus)
        {
            File.Delete(name);
        }

        _bytes = files.Where(file => !surplus.Contains(file.FullName)).Sum(file => file.Length);
        if (RuleLog.Take("DiskStore.Tidy", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"DiskStore.Tidy: {files.Length} file(s), {surplus.Count} thrown away");
        }
    }

    private string PathOf(string key)
    {
        return Path.Combine(_folder, key + Ending);
    }
}
