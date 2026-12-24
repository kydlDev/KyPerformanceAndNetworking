// LifecycleRules.cs - Which state follows when something happens to a feature (FND-04).

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>
///     Which state follows when something happens to a feature (FND-04). A failed feature stays off until the game is
///     started again. A feature that stood down is asked again in the next world. A signal that has no meaning in a
///     state changes nothing.
/// </summary>
internal static class LifecycleRules
{
    internal const string NoChange = "nothing to do in this state";

    private static readonly Dictionary<FeatureSignal, LifecycleStep> FromOff = new()
    {
        [FeatureSignal.SwitchedOn] = new LifecycleStep(FeatureState.Starting, LifecycleAction.Attach, "switched on")
    };

    private static readonly Dictionary<FeatureSignal, LifecycleStep> FromStarting = new()
    {
        [FeatureSignal.Attached] = new LifecycleStep(FeatureState.On, LifecycleAction.None, "every patch is attached"),
        [FeatureSignal.AttachFailed] =
            new LifecycleStep(FeatureState.Failed, LifecycleAction.None, "a patch did not attach"),
        [FeatureSignal.ConflictFound] =
            new LifecycleStep(FeatureState.StoodDown, LifecycleAction.Detach, "another mod does this"),
        [FeatureSignal.SwitchedOff] = new LifecycleStep(FeatureState.Off, LifecycleAction.Detach, "switched off"),
        [FeatureSignal.ErrorThrown] =
            new LifecycleStep(FeatureState.Failed, LifecycleAction.Detach, "an unexpected error")
    };

    private static readonly Dictionary<FeatureSignal, LifecycleStep> FromOn = new()
    {
        [FeatureSignal.CheckStarted] = new LifecycleStep(FeatureState.Checking, LifecycleAction.None, "check mode on"),
        [FeatureSignal.ConflictFound] =
            new LifecycleStep(FeatureState.StoodDown, LifecycleAction.Detach, "another mod does this"),
        [FeatureSignal.SwitchedOff] = new LifecycleStep(FeatureState.Off, LifecycleAction.Detach, "switched off"),
        [FeatureSignal.ErrorThrown] =
            new LifecycleStep(FeatureState.Failed, LifecycleAction.Detach, "an unexpected error"),
        [FeatureSignal.WorldClosed] =
            new LifecycleStep(FeatureState.On, LifecycleAction.ClearWorld, "the world was closed")
    };

    private static readonly Dictionary<FeatureSignal, LifecycleStep> FromChecking = new()
    {
        [FeatureSignal.CheckEnded] = new LifecycleStep(FeatureState.On, LifecycleAction.None, "check mode off"),
        [FeatureSignal.DifferenceFound] =
            new LifecycleStep(FeatureState.Failed, LifecycleAction.Detach, "not the game's result"),
        [FeatureSignal.ConflictFound] =
            new LifecycleStep(FeatureState.StoodDown, LifecycleAction.Detach, "another mod does this"),
        [FeatureSignal.SwitchedOff] = new LifecycleStep(FeatureState.Off, LifecycleAction.Detach, "switched off"),
        [FeatureSignal.ErrorThrown] =
            new LifecycleStep(FeatureState.Failed, LifecycleAction.Detach, "an unexpected error"),
        [FeatureSignal.WorldClosed] =
            new LifecycleStep(FeatureState.Checking, LifecycleAction.ClearWorld, "the world was closed")
    };

    private static readonly Dictionary<FeatureSignal, LifecycleStep> FromStoodDown = new()
    {
        [FeatureSignal.SwitchedOff] = new LifecycleStep(FeatureState.Off, LifecycleAction.None, "switched off"),
        [FeatureSignal.WorldClosed] =
            new LifecycleStep(FeatureState.Off, LifecycleAction.None, "asked again in the next world")
    };

    private static readonly Dictionary<FeatureSignal, LifecycleStep> FromFailed = new();

    private static readonly Dictionary<FeatureState, Dictionary<FeatureSignal, LifecycleStep>> Table = new()
    {
        [FeatureState.Off] = FromOff,
        [FeatureState.Starting] = FromStarting,
        [FeatureState.On] = FromOn,
        [FeatureState.Checking] = FromChecking,
        [FeatureState.StoodDown] = FromStoodDown,
        [FeatureState.Failed] = FromFailed
    };

    /// <summary>
    ///     The step that follows. Expected outcome: a step of the table, or the same state with nothing to do.
    /// </summary>
    internal static LifecycleStep Next(FeatureState state, FeatureSignal signal)
    {
        LifecycleStep step = Table[state].TryGetValue(signal, out LifecycleStep known)
            ? known
            : new LifecycleStep(state, LifecycleAction.None, NoChange);
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"LifecycleRules.Next: state={state}, signal={signal} -> {step}");
        }

        return step;
    }

    /// <summary>Are the feature's patches in the game in this state?</summary>
    internal static bool IsAttached(FeatureState state)
    {
        bool attached = state is FeatureState.On or FeatureState.Checking;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"LifecycleRules.IsAttached: state={state} -> {attached}");
        }

        return attached;
    }
}
