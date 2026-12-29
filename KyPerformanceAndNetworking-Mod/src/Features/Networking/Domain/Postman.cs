// Postman.cs - Brings every message to the PC that takes care of the object, and only once (OWN-06, OWN-07).

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     Brings every message to the PC that takes care of the object, and only once (OWN-06, OWN-07). The game sends it
///     to whom the sender takes for the owner, and everybody else throws it away. Here it waits for a moment when
///     nobody is the owner yet, the owner does not know it yet, or his PC has not made the object yet.
/// </summary>
/// <typeparam name="T">The game's message.</typeparam>
/// <typeparam name="TKey">The game's ID of an object.</typeparam>
internal sealed class Postman<T, TKey>
{
    /// <summary>Seconds a PC that is not the owner waits to become it, before it passes a message on.</summary>
    internal const double PassOnAfter = 0.5d;

    private readonly OnlyOnce _applied = new();
    private readonly OnlyOnce _passedOn = new();
    private readonly IPost<T, TKey> _post;
    private readonly HashSet<TKey> _stuck = new();
    private readonly List<Letter<T, TKey>> _waiting = new();

    internal Postman(IPost<T, TKey> post)
    {
        _post = post;
        RuleLog.Verbose($"Postman: {_waiting.Count} waiting");
    }

    internal int Waiting => _waiting.Count;

    /// <summary>
    ///     A message is about to leave this PC. Expected outcome: false when the game can send it itself.
    /// </summary>
    internal bool Leaves(Letter<T, TKey> letter, double now)
    {
        long owner = _post.OwnerOf(letter.About);

        // nobody is the owner: a server with this mod finds one, a server without it would lose the message
        bool serverFinds = owner == 0L && !_post.IsServer && _post.ServerDelivers;
        bool ownerActs = owner != 0L && (!_post.IsServer || _post.OwnerKnows(letter.About, owner));
        bool ready = owner == _post.Self || serverFinds || ownerActs;
        bool taken = !ready || Waits(letter.About);
        if (taken)
        {
            Hold(letter, now);
        }

        if (RuleLog.Due("Postman.Leaves", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Postman.Leaves", RuleLog.DetailSeconds,
                $"Postman.Leaves: message {letter.Id} about {letter.About}, returns {taken}");
        }

        return taken;
    }

    /// <summary>
    ///     A message passes the server. Expected outcome: false when the game's own way is right: it goes to the owner,
    ///     and he knows that he is it.
    /// </summary>
    internal bool Passes(Letter<T, TKey> letter, long target, double now)
    {
        long owner = _post.OwnerOf(letter.About);
        bool right = owner != 0L && owner == target && !Waits(letter.About);
        right = right && (owner == _post.Self || _post.OwnerKnows(letter.About, owner));
        if (!right)
        {
            Hold(letter, now);
            Round(now);
        }

        if (RuleLog.Due("Postman.Passes", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Postman.Passes", RuleLog.DetailSeconds,
                $"Postman.Passes: message {letter.Id} about {letter.About}, returns {!right}");
        }

        return !right;
    }

    /// <summary>A message arrived on this PC. Expected outcome: true when the game may act on it now.</summary>
    internal bool Arrives(Letter<T, TKey> letter, double now)
    {
        bool mine = _post.OwnerOf(letter.About) == _post.Self && _post.IsHere(letter.About) && !Waits(letter.About);

        // what was sent to everybody never waits: two PCs that are the owner one after the other would both act on it.
        // With this mod on the server it goes to the owner alone, so the sender's own copy counts for nothing
        bool act = mine ? _applied.IsNew(letter.Id, now) : letter.CameToAll && !_post.ServerDelivers;
        if (!mine && !letter.CameToAll)
        {
            Hold(letter, now);
        }

        if (RuleLog.Due("Postman.Arrives", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Postman.Arrives", RuleLog.DetailSeconds,
                $"Postman.Arrives: message {letter.Id} about {letter.About}, returns {act}");
        }

        return act;
    }

    /// <summary>
    ///     Tries again with everything that waits, in the order it came, and gives up what waited too long.
    /// </summary>
    internal void Round(double now)
    {
        _stuck.Clear();
        int i = 0;
        while (i < _waiting.Count)
        {
            Letter<T, TKey> letter = _waiting[i];

            // an earlier message about the same object still waits, so this one does too
            bool gone = !_stuck.Contains(letter.About) && Deliver(letter, now);
            if (!gone && now - letter.Since >= letter.Patience)
            {
                gone = true;
                _post.GiveUp(letter);
            }

            if (gone)
            {
                _waiting.RemoveAt(i);
            }
            else
            {
                i++;
                _stuck.Add(letter.About);
            }
        }

        if (RuleLog.Due("Postman.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Postman.Round", RuleLog.DetailSeconds, $"Postman.Round: {_waiting.Count} still waiting");
        }
    }

    internal void Clear()
    {
        RuleLog.Verbose($"Postman.Clear: {_waiting.Count} were waiting");
        _waiting.Clear();
        _applied.Clear();
        _passedOn.Clear();
    }

    private bool Waits(TKey about)
    {
        return RuleLog.Decision("Postman.Waits", _waiting.Exists(letter => letter.About.Equals(about)));
    }

    private void Hold(Letter<T, TKey> letter, double now)
    {
        letter.Since = now;
        _waiting.Add(letter);
        if (RuleLog.Due("Postman.Hold", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Postman.Hold", RuleLog.DetailSeconds,
                $"Postman.Hold: message {letter.Id} about {letter.About}, waits");
        }
    }

    private bool Deliver(Letter<T, TKey> letter, double now)
    {
        if (_post.IsServer && _post.OwnerOf(letter.About) == 0L)
        {
            _post.FindOwner(letter.About);
        }

        long owner = _post.OwnerOf(letter.About);
        bool done = false;
        if (owner == _post.Self)
        {
            done = _post.IsHere(letter.About);
            if (done && _applied.IsNew(letter.Id, now))
            {
                _post.Apply(letter);
            }
        }
        else if (owner != 0L)
        {
            done = _post.IsServer ? SendFromServer(letter, owner) : SendOn(letter, owner, now);
        }
        else
        {
            // nobody takes care of it yet
        }

        if (RuleLog.Due("Postman.Deliver", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Postman.Deliver", RuleLog.DetailSeconds,
                $"Postman.Deliver: message {letter.Id} about {letter.About}, returns {done}");
        }

        return done;
    }

    private bool SendFromServer(Letter<T, TKey> letter, long owner)
    {
        bool knows = _post.OwnerKnows(letter.About, owner);
        if (knows)
        {
            _post.Send(letter, owner);
        }
        else
        {
            _post.TellOwner(letter.About, owner);
        }

        if (RuleLog.Due("Postman.SendFromServer", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Postman.SendFromServer", RuleLog.DetailSeconds,
                $"Postman.SendFromServer: message {letter.Id} about {letter.About}, returns {knows}");
        }

        return knows;
    }

    // a player's PC: what it wanted to send itself goes out; what came to it by mistake is passed on once, not at once
    private bool SendOn(Letter<T, TKey> letter, long owner, double now)
    {
        bool own = !letter.CameToMe;
        bool passOn = letter.CameToMe && now - letter.Since >= PassOnAfter;
        bool done = own || passOn;
        if (own || (passOn && _passedOn.IsNew(letter.Id, now)))
        {
            _post.Send(letter, owner);
        }

        if (RuleLog.Due("Postman.SendOn", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Postman.SendOn", RuleLog.DetailSeconds,
                $"Postman.SendOn: message {letter.Id} about {letter.About}, returns {done}");
        }

        return done;
    }
}
