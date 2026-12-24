// ListenerPart.cs - A part of a feature that listens to the change tracker instead of patching the game (FND-01, 04).

using System;
using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

/// <summary>
///     A part of a feature that listens to the change tracker instead of patching the game (FND-01, FND-04), so that
///     every event of the game is caught only once.
/// </summary>
internal sealed class ListenerPart : IPatchPart
{
    private readonly Action _listen;
    private readonly Action _stop;
    private bool _listening;

    /// <param name="name">The name for the log.</param>
    /// <param name="listen">Begins to listen.</param>
    /// <param name="stop">Ends it; also called when it never began.</param>
    internal ListenerPart(string name, Action listen, Action stop)
    {
        Name = name;
        _listen = listen;
        _stop = stop;
        ModLog.Verbose($"ListenerPart: {name}");
    }

    /// <summary>The feature it is a part of.</summary>
    internal FeatureUnit Owner { get; set; }

    public string Name { get; }

    public IReadOnlyList<string> Methods { get; } = Array.Empty<string>();

    /// <summary>Expected outcome: false when the change tracker itself does not work.</summary>
    public bool Attach()
    {
        bool works = LifecycleRules.IsAttached(Changes.Unit.State);
        if (works)
        {
            _stop();
            FeatureBook.Listening = Owner;
            _listen();
            FeatureBook.Listening = null;
        }

        _listening = works;

        ModLog.Verbose($"ListenerPart.Attach: {Name} returns {works}");
        return works;
    }

    public bool Detach()
    {
        _stop();
        _listening = false;
        ModLog.Verbose($"ListenerPart.Detach: {Name}, tracker is {Changes.Unit.State}");
        return !_listening;
    }

    public string FindRival()
    {
        return RuleLog.Decision("ListenerPart.FindRival", (string)null);
    }
}
