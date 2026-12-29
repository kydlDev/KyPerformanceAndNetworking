// FeatureUnit.cs - One switchable feature: its state, its patches and the game methods it owns (FND-03, FND-04).

using System;
using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Execution;

namespace KyPerformanceAndNetworking.Features.Foundation.Application;

/// <summary>
///     One switchable feature: its state, its patches and the game methods it owns (FND-03, FND-04). Everything that
///     happens to it goes through <see cref="Signal" />; it fails alone and names itself once.
/// </summary>
internal sealed class FeatureUnit
{
    private readonly Action _clearWorld;
    private readonly PatchGroup _group;
    private readonly HookRegistry _hooks;
    private readonly Action<string> _warn;

    /// <param name="id">The plan's ID, for example NET-01.</param>
    /// <param name="group">The feature's patches.</param>
    /// <param name="hooks">The list of owned game methods, shared by all features.</param>
    /// <param name="clearWorld">Forgets everything about the world that was left; also runs after a removal.</param>
    /// <param name="warn">Writes a line the player sees in the log.</param>
    internal FeatureUnit(string id, PatchGroup group, HookRegistry hooks, Action clearWorld, Action<string> warn)
    {
        Id = id ?? throw new ArgumentNullException(nameof(id));
        _group = group ?? throw new ArgumentNullException(nameof(group));
        _hooks = hooks ?? throw new ArgumentNullException(nameof(hooks));
        _clearWorld = clearWorld ?? throw new ArgumentNullException(nameof(clearWorld));
        _warn = warn ?? throw new ArgumentNullException(nameof(warn));
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"FeatureUnit: made for {id}, game methods={group.Methods.Count}");
        }
    }

    internal string Id { get; }

    internal FeatureState State { get; private set; }

    /// <summary>
    ///     Do the settings ask for the feature? A feature that stood down is asked again in the next world.
    /// </summary>
    internal bool Wanted { get; set; }

    /// <summary>The names of its patches.</summary>
    internal IEnumerable<string> PartNames => _group.PartNames;

    /// <summary>Not attached, and that is right: the settings do not ask for it, or another mod does the job.</summary>
    internal bool OffOnPurpose => State == FeatureState.StoodDown || (State == FeatureState.Off && !Wanted);

    /// <summary>What the feature did, for the report.</summary>
    internal WorkCounter Counter { get; } = new();

    /// <summary>
    ///     Work to do once in every world, also when the feature is switched on in the middle of one. It must be
    ///     possible to run it twice; the feature's "clear world" undoes it.
    /// </summary>
    internal Action EnterWorld { get; set; } = () => { };

    /// <summary>Results compared with the game's own in check mode (FND-06).</summary>
    internal long Compared { get; private set; }

    /// <summary>Why the feature is in its state, for the status screen.</summary>
    internal string Reason { get; private set; } = "not switched on yet";

    /// <summary>
    ///     Check mode: was our result the game's own (FND-06)? Expected outcome: the same answer; after a difference
    ///     the feature is off until the game is started again.
    /// </summary>
    internal bool Compare(bool same, string detail)
    {
        Compared++;
        if (!same)
        {
            Signal(FeatureSignal.ErrorThrown, $"check mode found another result than the game's: {detail}");
        }

        if (RuleLog.Due($"FeatureUnit.Compare.{Id}", RuleLog.DetailSeconds))
        {
            RuleLog.Every($"FeatureUnit.Compare.{Id}", RuleLog.DetailSeconds,
                $"FeatureUnit.Compare: {Id}, same={same}, compared={Compared}, {detail}");
        }

        return same;
    }

    /// <summary>Another mod that does the same job, or null.</summary>
    internal string FindRival()
    {
        return RuleLog.Decision("FeatureUnit.FindRival", _group.FindRival());
    }

    /// <summary>
    ///     Something happened to the feature. Expected outcome: the state after it, with the patches attached exactly
    ///     when the state says so.
    /// </summary>
    /// <param name="signal">What happened.</param>
    /// <param name="detail">More about it for the log, for example the error or the other mod; may be null.</param>
    internal FeatureState Signal(FeatureSignal signal, string detail)
    {
        FeatureState before = State;
        LifecycleStep step = LifecycleRules.Next(before, signal);
        if (step.State != before)
        {
            State = step.State;
            Reason = string.IsNullOrEmpty(detail) ? step.Reason : $"{step.Reason}: {detail}";
        }

        Do(step.Action);
        if (State != before && State is FeatureState.Failed or FeatureState.StoodDown && State == step.State)
        {
            _warn($"{Id} is off: {Reason}. Everything else goes on.");
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"FeatureUnit.Signal: {Id}, signal={signal}, {before} -> {State}, reason={Reason}");
        }

        return State;
    }

    private void Do(LifecycleAction action)
    {
        switch (action)
        {
            case LifecycleAction.Attach:
                Attach();
                break;
            case LifecycleAction.Detach:
                Detach();
                break;
            case LifecycleAction.ClearWorld:
                _clearWorld();
                break;
            default:
                // nothing to do in this step
                break;
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"FeatureUnit.Do: {Id}, action={action}");
        }
    }

    private void Attach()
    {
        string problem = string.Join(", ", _hooks.Claim(Id, _group.Methods));
        if (problem.Length == 0 && !_group.Attach())
        {
            problem = $"{_group.FailedPart} does not fit this version of the game";
            _hooks.Release(Id);
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"FeatureUnit.Attach: {Id}, problem={RuleLog.Shown(problem)}");
        }

        Signal(problem.Length == 0 ? FeatureSignal.Attached : FeatureSignal.AttachFailed, problem);
    }

    private void Detach()
    {
        bool clean = _group.Detach();
        _hooks.Release(Id);
        _clearWorld();
        if (!clean)
        {
            _warn($"{Id}: could not remove {string.Join(", ", _group.Stuck)}. Restart the game to be rid of it.");
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"FeatureUnit.Detach: {Id}, clean={clean}");
        }
    }
}
