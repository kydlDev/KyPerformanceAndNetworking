// AgreementTests.cs - unit tests: no mod, old version, new version on either side (NET-22), and the guard (NET-19).

using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class AgreementTests
{
    private const string Old = "old-1";
    private const string New = "new-1";

    private static Agreement<int> With(params string[] own)
    {
        var agreement = new Agreement<int>();
        agreement.OwnIs(own);
        return agreement;
    }

    [Test]
    public void Both_ASideWithoutTheModCanNothing()
    {
        Assert.That(With(Old, New).Both(1, Old), Is.False);
    }

    [Test]
    public void Both_AnOldAndANewVersionUseWhatBothKnow()
    {
        Agreement<int> agreement = With(Old, New);
        agreement.Heard(1, Agreement<int>.Form, new[] { Old, "something nobody knows" });
        Assert.That(agreement.Both(1, Old), Is.True);
        Assert.That(agreement.Both(1, New), Is.False);
        Assert.That(agreement.Both(1, "something nobody knows"), Is.False);
    }

    [Test]
    public void TwoSides_TheFirstWordWasTooEarly_BothKnowInTheEnd_AndThenItIsQuiet()
    {
        Agreement<int> server = With(Old);
        Agreement<int> player = With(Old);

        // the server's first word was lost; the player speaks when his world begins
        bool serverAnswers = server.Heard(1, Agreement<int>.Form, new[] { Old });
        Assert.That(serverAnswers, Is.True);
        bool playerAnswers = player.Heard(1, Agreement<int>.Form, new[] { Old });
        Assert.That(player.Both(1, Old) && server.Both(1, Old), Is.True);
        Assert.That(playerAnswers, Is.True);
        Assert.That(server.Heard(1, Agreement<int>.Form, new[] { Old }), Is.False, "no word without an end");
    }

    [Test]
    public void Heard_AfterItWasSwitchedOffAndOnAgain_IsAnswered()
    {
        Agreement<int> agreement = With(Old);
        agreement.Heard(1, Agreement<int>.Form, new[] { Old });
        Assert.That(agreement.Heard(1, Agreement<int>.Form, new string[0]), Is.False, "it can nothing now");
        Assert.That(agreement.Heard(1, Agreement<int>.Form, new[] { Old }), Is.True);
    }

    [Test]
    public void Both_AnotherFormOfMessagesCountsAsNoMod()
    {
        Agreement<int> agreement = With(Old);
        agreement.Heard(1, Agreement<int>.Form + 1, new[] { Old });
        Assert.That(agreement.Both(1, Old), Is.False);
    }

    [Test]
    public void Both_EndsWhenEitherSideTakesItBack()
    {
        Agreement<int> agreement = With(Old, New);
        agreement.Heard(1, Agreement<int>.Form, new[] { Old, New });
        Assert.That(agreement.OwnIs(new[] { Old }), Is.True);
        Assert.That(agreement.Both(1, New), Is.False);
        agreement.Heard(1, Agreement<int>.Form, new string[0]);
        Assert.That(agreement.Both(1, Old), Is.False);
    }

    [Test]
    public void OwnIs_TheSameListIsNoNews()
    {
        Assert.That(With(Old, New).OwnIs(new[] { New, Old }), Is.False);
    }

    [Test]
    public void Left_IsForgotten()
    {
        Agreement<int> agreement = With(Old);
        agreement.Heard(1, Agreement<int>.Form, new[] { Old });
        agreement.Left(1);
        Assert.That(agreement.Both(1, Old), Is.False);
    }

    [Test]
    public void Allows_StopsAFloodForTheRestOfTheSecond()
    {
        var guard = new MessageGuard<int>();
        int read = 0;
        for (int i = 0; i < 2 * MessageGuard<int>.PerSecond; i++)
        {
            read += guard.Allows(1, 100, 5d) ? 1 : 0;
        }

        Assert.That(read, Is.EqualTo(MessageGuard<int>.PerSecond));
        Assert.That(guard.Allows(2, 100, 5d), Is.True, "another side is not touched");
        Assert.That(guard.Allows(1, 100, 6.1d), Is.True, "the next second starts new");
        Assert.That(guard.Allows(1, MessageGuard<int>.Largest + 1, 8d), Is.False);
    }
}
