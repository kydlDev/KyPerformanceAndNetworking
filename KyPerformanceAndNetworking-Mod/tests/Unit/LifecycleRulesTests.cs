// LifecycleRulesTests.cs - unit tests of the feature life cycle table (FND-04).

using System;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class LifecycleRulesTests
{
    private static readonly FeatureState[] States = (FeatureState[])Enum.GetValues(typeof(FeatureState));
    private static readonly FeatureSignal[] Signals = (FeatureSignal[])Enum.GetValues(typeof(FeatureSignal));

    [TestCase(FeatureState.Off, FeatureSignal.SwitchedOn, FeatureState.Starting, LifecycleAction.Attach)]
    [TestCase(FeatureState.Starting, FeatureSignal.Attached, FeatureState.On, LifecycleAction.None)]
    [TestCase(FeatureState.Starting, FeatureSignal.AttachFailed, FeatureState.Failed, LifecycleAction.None)]
    [TestCase(FeatureState.Starting, FeatureSignal.ConflictFound, FeatureState.StoodDown, LifecycleAction.Detach)]
    [TestCase(FeatureState.Starting, FeatureSignal.SwitchedOff, FeatureState.Off, LifecycleAction.Detach)]
    [TestCase(FeatureState.Starting, FeatureSignal.ErrorThrown, FeatureState.Failed, LifecycleAction.Detach)]
    [TestCase(FeatureState.On, FeatureSignal.CheckStarted, FeatureState.Checking, LifecycleAction.None)]
    [TestCase(FeatureState.On, FeatureSignal.ConflictFound, FeatureState.StoodDown, LifecycleAction.Detach)]
    [TestCase(FeatureState.On, FeatureSignal.SwitchedOff, FeatureState.Off, LifecycleAction.Detach)]
    [TestCase(FeatureState.On, FeatureSignal.ErrorThrown, FeatureState.Failed, LifecycleAction.Detach)]
    [TestCase(FeatureState.On, FeatureSignal.WorldClosed, FeatureState.On, LifecycleAction.ClearWorld)]
    [TestCase(FeatureState.Checking, FeatureSignal.CheckEnded, FeatureState.On, LifecycleAction.None)]
    [TestCase(FeatureState.Checking, FeatureSignal.DifferenceFound, FeatureState.Failed, LifecycleAction.Detach)]
    [TestCase(FeatureState.Checking, FeatureSignal.ConflictFound, FeatureState.StoodDown, LifecycleAction.Detach)]
    [TestCase(FeatureState.Checking, FeatureSignal.SwitchedOff, FeatureState.Off, LifecycleAction.Detach)]
    [TestCase(FeatureState.Checking, FeatureSignal.ErrorThrown, FeatureState.Failed, LifecycleAction.Detach)]
    [TestCase(FeatureState.Checking, FeatureSignal.WorldClosed, FeatureState.Checking, LifecycleAction.ClearWorld)]
    [TestCase(FeatureState.StoodDown, FeatureSignal.SwitchedOff, FeatureState.Off, LifecycleAction.None)]
    [TestCase(FeatureState.StoodDown, FeatureSignal.WorldClosed, FeatureState.Off, LifecycleAction.None)]
    public void Next_FollowsTheTable(int state, int signal, int expected, int action)
    {
        LifecycleStep step = LifecycleRules.Next((FeatureState)state, (FeatureSignal)signal);
        Assert.That(step.State, Is.EqualTo((FeatureState)expected));
        Assert.That(step.Action, Is.EqualTo((LifecycleAction)action));
        Assert.That(step.Reason, Is.Not.Empty.And.Not.EqualTo(LifecycleRules.NoChange));
        Assert.That(step.ToString(), Does.Contain(step.Reason));
    }

    [Test]
    public void Next_EveryOtherPairChangesNothing()
    {
        int unchanged = 0;
        foreach (FeatureState state in States)
        {
            foreach (FeatureSignal signal in Signals)
            {
                LifecycleStep step = LifecycleRules.Next(state, signal);
                if (step.Reason != LifecycleRules.NoChange)
                {
                    continue;
                }

                unchanged++;
                Assert.That(step.State, Is.EqualTo(state));
                Assert.That(step.Action, Is.EqualTo(LifecycleAction.None));
            }
        }

        // 6 states x 10 signals, 19 of them in the table above
        Assert.That(unchanged, Is.EqualTo(States.Length * Signals.Length - 19));
    }

    [Test]
    public void Next_AFailedFeatureStaysOffForTheSession()
    {
        Assert.That(Signals.All(s => LifecycleRules.Next(FeatureState.Failed, s).State == FeatureState.Failed));
    }

    [Test]
    public void Next_LeavingAnAttachedStateAlwaysDetaches()
    {
        foreach (FeatureState state in States.Where(LifecycleRules.IsAttached))
        {
            foreach (LifecycleStep step in Signals.Select(s => LifecycleRules.Next(state, s)))
            {
                Assert.That(step.Action == LifecycleAction.Detach, Is.EqualTo(!LifecycleRules.IsAttached(step.State)));
            }
        }
    }

    [Test]
    public void IsAttached_OnlyWhileWorking()
    {
        Assert.That(States.Where(LifecycleRules.IsAttached), Is.EquivalentTo(new[]
        {
            FeatureState.On,
            FeatureState.Checking
        }));
    }
}
