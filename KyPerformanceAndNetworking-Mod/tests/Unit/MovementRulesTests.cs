// MovementRulesTests.cs - unit tests: what may rest, and when the ground is looked at again (SIM-06, SIM-07).

using KyPerformanceAndNetworking.Features.Movement.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class MovementRulesTests
{
    private static readonly (float X, float Y, float Z) Here = (1f, 2f, 3f);
    private static readonly (float X, float Y, float Z) There = (1f, 2f, 3.0001f);
    private static readonly (float X, float Y, float Z, float W) Turn = (0f, 0f, 0f, 1f);

    [Test]
    public void Rest_BeginsWhenAStepChangedNothing()
    {
        var state = new RestState();
        state.Note(5, 1, Here, Turn, 1, true);
        Assert.That(state.IsStill(5, 1, Here, Turn), Is.False);
        state.Note(5, 1, Here, Turn, 2, true);
        Assert.That(state.IsStill(5, 1, Here, Turn), Is.True);
    }

    [Test]
    public void Rest_NeverBeginsWithASecondStepInOneFrame()
    {
        var state = new RestState();
        state.Note(5, 1, Here, Turn, 1, true);
        state.Note(5, 1, Here, Turn, 1, true);
        Assert.That(state.IsStill(5, 1, Here, Turn), Is.False);
        state.Note(5, 1, Here, Turn, 2, true);
        state.Note(5, 1, Here, Turn, 2, true);
        Assert.That(state.IsStill(5, 1, Here, Turn), Is.True);
    }

    [Test]
    public void MayBeStill_IsNeverStricterThanIsStill()
    {
        var state = new RestState();
        Assert.That(state.MayBeStill(5, 1), Is.False);
        state.Note(5, 1, Here, Turn, 1, true);
        Assert.That(state.MayBeStill(5, 1), Is.False);
        state.Note(5, 1, Here, Turn, 2, true);
        Assert.Multiple(() =>
        {
            Assert.That(state.MayBeStill(5, 1), Is.True);
            Assert.That(state.MayBeStill(6, 1), Is.False);
            Assert.That(state.MayBeStill(5, 2), Is.False);
        });
    }

    [Test]
    public void Rest_EndsWithAnyChange()
    {
        var state = new RestState();
        state.Note(5, 1, Here, Turn, 3, true);
        state.Note(5, 1, Here, Turn, 4, true);
        Assert.Multiple(() =>
        {
            Assert.That(state.IsStill(6, 1, Here, Turn), Is.False);
            Assert.That(state.IsStill(5, 2, Here, Turn), Is.False);
            Assert.That(state.IsStill(5, 1, There, Turn), Is.False);
            Assert.That(state.IsStill(5, 1, Here, (0f, 0f, 0.1f, 1f)), Is.False);
        });
    }

    [Test]
    public void Rest_NeverWhileTheGameStillCalculates()
    {
        var state = new RestState();
        state.Note(5, 1, Here, Turn, 5, false);
        state.Note(5, 1, Here, Turn, 6, false);
        Assert.That(state.IsStill(5, 1, Here, Turn), Is.False);
    }

    [TestCase(true, false, 0.3f, 0.3f, true)]
    [TestCase(true, false, 0.4f, 0.4f, false)]
    [TestCase(true, true, 0f, 0f, false)]
    [TestCase(false, false, 0f, 0f, false)]
    public void Ground_IsLookedAtAgainAfterHalfAMetre(bool known, bool matters, float east, float north, bool keeps)
    {
        Assert.That(GroundLooks.MayKeep(known, matters, east, north), Is.EqualTo(keeps));
    }
}
