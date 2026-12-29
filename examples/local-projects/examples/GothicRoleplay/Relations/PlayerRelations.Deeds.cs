using GothicRoleplay.Players.Diary;

namespace GothicRoleplay.Relations;

/// <summary>What the player did to somebody, and who hears about it.</summary>
public sealed partial class PlayerRelations
{
    /// <summary>A conversation. Counts once in a while, so clicking makes nobody a friend.</summary>
    public void Talk(NpcIdentity npc, Settings settings, DateTimeOffset now)
    {
        if (npc.Community.Length == 0)
        {
            return;
        }

        RelationRules rules = settings.Relations;
        NpcBond bond = BondWith(npc);

        if (bond.LastTalkAt is { } last && now - last < TimeSpan.FromMinutes(rules.TalkCooldownMinutes))
        {
            return;
        }

        npcs[npc.Key] = bond with { Talks = bond.Talks + 1, LastTalkAt = now };
        if (bond.Affinity < rules.TalkLimit)
        {
            Do("talk", npc, () => Change(npc, Math.Min(rules.Talk, rules.TalkLimit - bond.Affinity), settings));
        }
    }

    public void Hit(NpcIdentity npc, Settings settings)
    {
        if (npc.Community.Length == 0)
        {
            return;
        }

        NpcBond bond = BondWith(npc);
        npcs[npc.Key] = bond with { Hits = bond.Hits + 1 };
        Do("hit", npc, () => Change(npc, settings.Relations.Hit, settings));
    }

    public void Kill(NpcIdentity npc, Settings settings)
    {
        Do("kill", npc, () => RewardEnemies(npc.Faction, settings));
        if (npc.Community.Length == 0)
        {
            return;
        }

        NpcBond bond = BondWith(npc);
        npcs[npc.Key] = bond with { Kills = bond.Kills + 1 };
        Do("kill", npc, () => Change(npc, settings.Relations.Kill, settings));
    }

    /// <summary>
    /// The effect of a mission: separately the affinity of this character and the reputation in its community (and among
    /// allies).
    /// </summary>
    public void Reward(NpcIdentity npc, int affinity, int reputation, Settings settings)
    {
        if (npc.Community.Length == 0)
        {
            return;
        }

        NpcBond bond = BondWith(npc);
        SetAffinity(bond, bond.Affinity + affinity);
        ChangeReputation(npc.Community, reputation, settings);
    }

    private void RewardEnemies(string faction, Settings settings)
    {
        foreach ((string id, CommunityDef community) in settings.Communities)
        {
            bool hates = community.Factions.Any(member =>
                settings.Factions.GetValueOrDefault(member)?.GetValueOrDefault(faction) is Relation.Hostile or Relation.Fear);

            if (hates)
            {
                AddReputation(id, settings.Relations.EnemyKill);
            }
        }
    }

    private void Do(string name, NpcIdentity npc, Action change)
    {
        deed = new DiaryCause(name, npc.Key);
        change();
        deed = DiaryCause.None;
    }

    /// <summary>Reputation in a community; a part goes to its allies.</summary>
    public void ChangeReputation(string community, double amount, Settings settings)
    {
        AddReputation(community, amount);
        if (!settings.Communities.TryGetValue(community, out CommunityDef? definition))
        {
            return;
        }

        foreach ((string ally, double share) in definition.Allies)
        {
            AddReputation(ally, amount * share);
        }
    }

    private void Change(NpcIdentity npc, int amount, Settings settings)
    {
        NpcBond bond = npcs[npc.Key];
        SetAffinity(bond, bond.Affinity + amount);
        ChangeReputation(npc.Community, amount * settings.Relations.CommunityShare, settings);
    }
}
