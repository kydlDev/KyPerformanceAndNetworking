// FrameBudgetTests.cs - unit tests in virtual time: work that can wait never adds up in one frame (FND-02).

using System;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class FrameBudgetTests
{
    private const double Usual = 16.7d;

    private static FrameBudget Settled()
    {
        var budget = new FrameBudget();
        for (int i = 0; i < 200; i++)
        {
            budget.Open(Usual, false);
        }

        return budget;
    }

    [Test]
    public void Open_EvenFrames_GrowsToTheMostAndNoFurther()
    {
        Assert.That(Settled().TotalMs, Is.EqualTo(FrameBudget.MostMs).Within(1e-9));
    }

    [Test]
    public void Open_AlwaysSlowPc_IsNotLate()
    {
        var budget = new FrameBudget();
        for (int i = 0; i < 200; i++)
        {
            budget.Open(40d, false);
        }

        Assert.That(budget.TotalMs, Is.EqualTo(FrameBudget.MostMs).Within(1e-9));
    }

    [Test]
    public void Open_LateFrames_ShrinkToTheLeastAndNoFurther()
    {
        FrameBudget budget = Settled();
        budget.Open(Usual * 1.5d, false);
        Assert.That(budget.TotalMs, Is.LessThan(FrameBudget.MostMs).And.GreaterThan(FrameBudget.LeastMs));
        for (int i = 0; i < 5; i++)
        {
            budget.Open(Usual * 2.2d, false);
        }

        Assert.That(budget.TotalMs, Is.EqualTo(FrameBudget.LeastMs));
    }

    [Test]
    public void Open_AfterAFreeze_RestsAFewFrames_AndTheUsualFrameStays()
    {
        FrameBudget budget = Settled();
        budget.Open(500d, false);
        Assert.That(budget.UsualFrameMs, Is.EqualTo(Usual).Within(1e-6));
        for (int i = 1; i < FrameBudget.RestFrames; i++)
        {
            Assert.That(budget.TotalMs, Is.EqualTo(FrameBudget.LeastMs));
            budget.Open(Usual, false);
        }

        Assert.That(budget.TotalMs, Is.EqualTo(FrameBudget.LeastMs));
        budget.Open(Usual, false);
        Assert.That(budget.TotalMs, Is.GreaterThan(FrameBudget.LeastMs));
    }

    [Test]
    public void Grant_AfterAVeryLongFrame_NothingThatCanWait()
    {
        FrameBudget budget = Settled();
        budget.Open(Usual * 2.1d, false);
        Assert.That(budget.Grant(WorkPriority.High, 4d, false), Is.Zero);
        Assert.That(budget.Grant(WorkPriority.Low, 4d, true), Is.EqualTo(4d), "what is overdue is done");
        budget.Open(Usual, false);
        Assert.That(budget.Grant(WorkPriority.High, 4d, false), Is.GreaterThan(0d));
    }

    [Test]
    public void Open_APcThatStaysSlow_WorksOn()
    {
        FrameBudget budget = Settled();
        for (int i = 0; i < 300; i++)
        {
            budget.Open(Usual * 4d, false);
        }

        Assert.That(budget.UsualFrameMs, Is.EqualTo(Usual * 4d).Within(1d));
        Assert.That(budget.Grant(WorkPriority.High, 4d, false), Is.EqualTo(4d));
    }

    [Test]
    public void Open_Loading_GetsTheLargeShare()
    {
        var budget = new FrameBudget();
        budget.Open(500d, true);
        Assert.That(budget.TotalMs, Is.EqualTo(FrameBudget.LoadingMs));
    }

    [Test]
    public void Grant_NeverMoreThanWanted_AndLeastWhenAllIsSpent()
    {
        FrameBudget budget = Settled();
        Assert.That(budget.Grant(WorkPriority.High, 4d, false), Is.EqualTo(4d));
        budget.Spend(100d);
        Assert.That(budget.Grant(WorkPriority.High, 4d, false), Is.EqualTo(1d));
        Assert.That(budget.Grant(WorkPriority.Medium, 4d, false), Is.EqualTo(0.5d));
        Assert.That(budget.Grant(WorkPriority.Low, 4d, false), Is.EqualTo(0.25d));
        Assert.That(budget.Grant(WorkPriority.Low, 4d, true), Is.EqualTo(4d));
        budget.Clear();
        Assert.That(budget.TotalMs, Is.EqualTo(FrameBudget.LeastMs));
        Assert.That(budget.UsualFrameMs, Is.Zero);
    }

    [Test]
    public void AllWorkTogether_StaysInTheFramesTime()
    {
        var random = new Random(3);
        var budget = new FrameBudget();
        for (int frame = 0; frame < 5000; frame++)
        {
            budget.Open(Usual * (0.9d + random.NextDouble() * 0.6d), false);
            double spent = 0d;
            foreach (WorkPriority priority in new[] { WorkPriority.High, WorkPriority.Medium, WorkPriority.Low })
            {
                double granted = budget.Grant(priority, 4d, false);
                spent = budget.Spend(granted);
            }

            // the leasts of the two later kinds may come on top
            Assert.That(spent, Is.LessThanOrEqualTo(budget.TotalMs + 0.75d));
        }
    }
}
