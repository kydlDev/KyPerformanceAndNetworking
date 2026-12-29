// PostmanStepTests.cs - unit tests: one message at a time, who sends it, who holds it and who acts (OWN-06).

using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class PostmanStepTests
{
    private const long Server = 1L;
    private const long Me = 2L;
    private const long Other = 3L;

    [TestCase(Me)]
    [TestCase(0L)]
    [TestCase(Other)]
    public void Leaves_APlayer_LetsTheGameSend(long owner)
    {
        var post = new Post { Owner = owner };
        var postman = new Postman<string, int>(post);
        Assert.That(postman.Leaves(NewLetter(1L), 10d), Is.False);
        Assert.That(postman.Waiting, Is.Zero);
    }

    [Test]
    public void Leaves_NobodyFindsAnOwner_SoItWaits_AndIsGivenUp()
    {
        var post = new Post { Owner = 0L, ServerDelivers = false };
        var postman = new Postman<string, int>(post);
        Assert.That(postman.Leaves(NewLetter(1L), 10d), Is.True);
        postman.Round(12.9d);
        Assert.That(post.GivenUp, Is.Empty);
        postman.Round(13d);
        Assert.That(post.GivenUp, Is.EqualTo(new[] { 1L }));
        Assert.That(postman.Waiting, Is.Zero);
    }

    [Test]
    public void Passes_ForTheServerItself()
    {
        var post = new Post { Self = Server, IsServer = true, Owner = Server };
        Assert.That(new Postman<string, int>(post).Passes(NewLetter(1L), Server, 10d), Is.False);
    }

    [Test]
    public void Passes_ToAnotherOwnerThanMeant_GoesToHimAtOnce()
    {
        var post = new Post { Self = Server, IsServer = true, Owner = Other, Knows = true };
        var postman = new Postman<string, int>(post);
        Assert.That(postman.Passes(NewLetter(1L), Me, 10d), Is.True);
        Assert.That(post.SentTo, Is.EqualTo(new[] { (1L, Other) }));
        Assert.That(postman.Waiting, Is.Zero);
    }

    [Test]
    public void Arrives_ForMe_CountsOnce()
    {
        var postman = new Postman<string, int>(new Post { Owner = Me });
        Assert.That(postman.Arrives(NewLetter(1L), 10d), Is.True);
        Assert.That(postman.Arrives(NewLetter(1L), 10d), Is.False);
        Assert.That(postman.Waiting, Is.Zero);
        postman.Clear();
        Assert.That(postman.Arrives(NewLetter(1L), 10d), Is.True);
    }

    [Test]
    public void Round_AfterOneThatWaits_NothingOvertakes()
    {
        var post = new Post { Owner = Other };
        var postman = new Postman<string, int>(post);
        Letter<string, int> first = NewLetter(1L);
        first.CameToMe = true;
        Assert.That(postman.Arrives(first, 10d), Is.False);
        Assert.That(postman.Leaves(NewLetter(2L), 10d), Is.True);
        postman.Round(10.1d);
        Assert.That(post.SentTo, Is.Empty);
        postman.Round(10d + Postman<string, int>.PassOnAfter);
        Assert.That(post.SentTo, Is.EqualTo(new[] { (1L, Other), (2L, Other) }));
        Assert.That(post.Told, Is.Zero);
    }

    [Test]
    public void Clear_ForgetsWhatWasPassedOnAndWhatWaits()
    {
        var post = new Post { Owner = Other };
        var postman = new Postman<string, int>(post);
        for (int time = 0; time < 2; time++)
        {
            Letter<string, int> letter = NewLetter(1L);
            letter.CameToMe = true;
            postman.Arrives(letter, 10d);
            postman.Round(11d);
            Assert.That(post.SentTo, Has.Count.EqualTo(time + 1));
            postman.Arrives(letter, 11d);
            postman.Clear();
            Assert.That(postman.Waiting, Is.Zero);
        }
    }

    [Test]
    public void Round_OfTheServer_LooksForAnOwner_AndTellsHim()
    {
        var post = new Post { Self = Server, IsServer = true, Owner = 0L };
        var postman = new Postman<string, int>(post);
        Assert.That(postman.Leaves(NewLetter(1L), 10d), Is.True);
        postman.Round(10d);
        Assert.That(post.Looked, Is.EqualTo(1));
        post.Owner = Other;
        postman.Round(10.1d);
        Assert.That(post.Looked, Is.EqualTo(1));
        Assert.That(post.Told, Is.EqualTo(1));
        Assert.That(post.SentTo, Is.Empty);
        post.Knows = true;
        postman.Round(10.2d);
        Assert.That(post.SentTo, Is.EqualTo(new[] { (1L, Other) }));
    }

    private static Letter<string, int> NewLetter(long id)
    {
        return new Letter<string, int> { Content = "hit", Id = id, About = 7, Patience = 3d };
    }

    private sealed class Post : IPost<string, int>
    {
        internal long Owner { get; set; }

        internal bool Knows { get; set; }

        internal int Looked { get; private set; }

        internal int Told { get; private set; }

        internal List<long> GivenUp { get; } = new();

        internal List<(long Id, long Target)> SentTo { get; } = new();

        public long Self { get; set; } = Me;

        public bool IsServer { get; set; }

        public bool ServerDelivers { get; set; } = true;

        public long OwnerOf(int about)
        {
            return Owner;
        }

        public bool IsHere(int about)
        {
            return true;
        }

        public bool OwnerKnows(int about, long owner)
        {
            return Knows;
        }

        public void TellOwner(int about, long owner)
        {
            Told++;
        }

        public void FindOwner(int about)
        {
            Looked++;
        }

        public void Apply(Letter<string, int> letter)
        {
            // nothing here is for this PC
        }

        public void Send(Letter<string, int> letter, long target)
        {
            SentTo.Add((letter.Id, target));
        }

        public void GiveUp(Letter<string, int> letter)
        {
            GivenUp.Add(letter.Id);
        }
    }
}
