// LifecycleStep.cs - One decision of the life cycle: the next state, what to do and why (FND-04).

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>One decision of the life cycle: the next state, what to do and why (FND-04).</summary>
internal readonly record struct LifecycleStep
{
    internal LifecycleStep(FeatureState state, LifecycleAction action, string reason)
    {
        State = state;
        Action = action;
        Reason = reason;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"LifecycleStep: state={state}, action={action}, reason={reason}");
        }
    }

    internal FeatureState State { get; }

    internal LifecycleAction Action { get; }

    internal string Reason { get; }

    public override string ToString()
    {
        return RuleLog.Decision("LifecycleStep.ToString", $"{State}, do {Action} ({Reason})");
    }
}
