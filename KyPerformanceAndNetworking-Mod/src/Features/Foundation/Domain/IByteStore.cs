// IByteStore.cs - A place where finished work is kept until the next time (FND-12).

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>
///     A place where finished work is kept until the next time (FND-12). It is only a copy: without it everything is
///     made again. Called from any thread.
/// </summary>
internal interface IByteStore
{
    /// <summary>
    ///     Expected outcome: exactly the bytes that were written, or null when they are not there or damaged.
    /// </summary>
    byte[] Read(string key);

    /// <summary>Another thread writes them; the caller does not touch them any more.</summary>
    void Write(string key, byte[] content);
}
