namespace GothicRoleplay.Life;

/// <summary>One player asks another to trade.</summary>
public sealed record TradeInvite(string From, string To, TimeSpan Until);

/// <summary>Invitations waiting for an answer. Whoever was refused cannot ask the same person again for a while.</summary>
public sealed class TradeInvites
{
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan Rest = TimeSpan.FromSeconds(20);

    private readonly List<TradeInvite> waiting = [];
    private readonly Dictionary<(string From, string To), TimeSpan> refused = [];

    public TradeInvite? To(string player) => waiting.Find(invite => invite.To == player);

    /// <returns>False: that person is already being asked, or has just refused.</returns>
    public bool TryAsk(string from, string to, TimeSpan now)
    {
        if (To(to) is not null || (refused.TryGetValue((from, to), out TimeSpan until) && now < until))
        {
            return false;
        }

        waiting.RemoveAll(invite => invite.From == from);
        waiting.Add(new TradeInvite(from, to, now + Patience));
        return true;
    }

    public void Accept(TradeInvite invite)
    {
        waiting.Remove(invite);
        refused.Remove((invite.From, invite.To));
    }

    public void Refuse(TradeInvite invite, TimeSpan now)
    {
        waiting.Remove(invite);
        refused[(invite.From, invite.To)] = now + Rest;
    }

    /// <summary>Invitations nobody answered in time. They wait no longer.</summary>
    public IReadOnlyList<TradeInvite> TakeExpired(TimeSpan now)
    {
        TradeInvite[] late = [.. waiting.Where(invite => now >= invite.Until)];
        foreach (TradeInvite invite in late)
        {
            Refuse(invite, now);
        }

        return late;
    }

    /// <returns>The invitations that player had to do with.</returns>
    public IReadOnlyList<TradeInvite> Forget(string player)
    {
        TradeInvite[] gone = [.. waiting.Where(invite => invite.From == player || invite.To == player)];
        waiting.RemoveAll(gone.Contains);
        return gone;
    }
}
