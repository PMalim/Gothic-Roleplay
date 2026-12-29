using GothicRoleplay.Players.Diary;

namespace GothicRoleplay.Relations;

/// <summary>
/// Relations of one player with the world: the affinity of every NPC met and the reputation in communities (farms, cities).
/// A deed towards an NPC changes its affinity, partly the reputation in its community and to a smaller part among its
/// allies. Logic only, without the server and the database.
/// </summary>
public sealed partial class PlayerRelations
{
    private readonly Dictionary<string, NpcBond> npcs = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, int> communities = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> vendettas = new(StringComparer.OrdinalIgnoreCase);
    private double recovered;
    /// <summary>What the player is doing to somebody right now; time heals without a word.</summary>
    private DiaryCause deed;
    private bool isSilent;

    /// <summary>A kind from <see cref="DiaryKinds"/>, whom it concerns, the change, the value now and the cause when it is known here.</summary>
    public event Action<string, string, int, int, DiaryCause>? Changed;

    public PlayerRelations(
        IEnumerable<NpcBond>? npcs = null,
        IEnumerable<KeyValuePair<string, int>>? communities = null,
        IEnumerable<string>? vendettas = null)
    {
        this.vendettas.UnionWith(vendettas ?? []);
        foreach (NpcBond bond in npcs ?? [])
        {
            this.npcs[bond.Key] = bond;
        }

        foreach ((string community, int reputation) in communities ?? [])
        {
            this.communities[community] = reputation;
        }
    }

    public IReadOnlyCollection<NpcBond> Npcs => npcs.Values;
    public IReadOnlyDictionary<string, int> Communities => communities;
    /// <summary>Communities in which the player killed somebody for good. Time does not heal it.</summary>
    public IReadOnlyCollection<string> Vendettas => vendettas;

    public bool HasVendetta(string community) => vendettas.Contains(community);

    public void SwearVendetta(string community)
    {
        if (vendettas.Add(community))
        {
            Tell(DiaryKinds.Vendetta, community, 0, 1);
        }
    }

    public int AffinityOf(string npc) => npcs.GetValueOrDefault(npc)?.Affinity ?? 0;

    public int ReputationIn(string community) => communities.GetValueOrDefault(community);

    /// <summary>Time heals wounds: negative values return to zero. Positive ones stay.</summary>
    public void Recover(double gameHours, RelationRules rules)
    {
        recovered += rules.RecoverPerDay * gameHours / 24;
        int points = (int)recovered;
        if (points <= 0)
        {
            return;
        }

        recovered -= points;
        isSilent = true;
        foreach (NpcBond bond in npcs.Values.Where(bond => bond.Affinity < 0).ToArray())
        {
            SetAffinity(bond, Math.Min(0, bond.Affinity + points));
        }

        foreach ((string community, int reputation) in communities.Where(pair => pair.Value < 0).ToArray())
        {
            SetReputation(community, Math.Min(0, reputation + points));
        }

        isSilent = false;
    }

    /// <summary>Sets a value directly, without touching allies.</summary>
    public void SetReputation(string community, int reputation)
    {
        int before = ReputationIn(community);
        communities[community] = Clamp(reputation);
        Tell(DiaryKinds.Reputation, community, before, communities[community]);
    }

    public void SetAffinity(NpcIdentity npc, int affinity) => SetAffinity(BondWith(npc), affinity);

    private void SetAffinity(NpcBond bond, int affinity)
    {
        npcs[bond.Key] = bond with { Affinity = Clamp(affinity) };
        Tell(DiaryKinds.Affinity, bond.Key, bond.Affinity, npcs[bond.Key].Affinity);
    }

    /// <summary>As if the two had never met.</summary>
    public bool ForgetNpc(string npc)
    {
        if (!npcs.Remove(npc, out NpcBond? bond))
        {
            return false;
        }

        Tell(DiaryKinds.Affinity, npc, bond.Affinity, 0);
        return true;
    }

    public bool EndVendetta(string community)
    {
        if (!vendettas.Remove(community))
        {
            return false;
        }

        Tell(DiaryKinds.Vendetta, community, 1, 0);
        return true;
    }

    public void Forgive()
    {
        foreach (string community in vendettas.ToArray())
        {
            EndVendetta(community);
        }

        foreach (NpcBond bond in npcs.Values.Where(bond => bond.Affinity < 0).ToArray())
        {
            SetAffinity(bond, 0);
        }

        foreach ((string community, _) in communities.Where(pair => pair.Value < 0).ToArray())
        {
            SetReputation(community, 0);
            communities.Remove(community);
        }
    }

    private NpcBond BondWith(NpcIdentity npc)
    {
        NpcBond known = npcs.GetValueOrDefault(npc.Key) ?? new NpcBond
        {
            Key = npc.Key,
            Name = npc.Name,
            Label = npc.Label,
            Community = npc.Community,
        };

        return known with { Name = npc.Name, Label = npc.Label, Community = npc.Community };
    }

    private void AddReputation(string community, double amount)
    {
        int points = (int)Math.Round(amount, MidpointRounding.AwayFromZero);
        if (points != 0)
        {
            SetReputation(community, ReputationIn(community) + points);
        }
    }

    private void Tell(string kind, string subject, int before, int after)
    {
        if (before != after && !isSilent)
        {
            Changed?.Invoke(kind, subject, after - before, after, deed);
        }
    }

    private static int Clamp(int value) => Math.Clamp(value, -RelationRules.Limit, RelationRules.Limit);
}
