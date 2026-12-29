namespace GothicRoleplay.Agents;

/// <summary>How fights between players and groups of NPCs start and go on.</summary>
public sealed partial class AgentDirector
{
    private readonly FightGround<NpcAgent> ground = new();

    /// <summary>The player hit a member of a group: from now on it concerns everybody within the alarm radius.</summary>
    private void Offend(NpcAgent victim, Player player, double grudgeHours)
    {
        if (victim.IsSlaughtered)
        {
            return;
        }

        string name = SafeName(player);
        if (StartFight(victim.Faction, name, GameHours(grudgeHours)))
        {
            Log($"{name} attacks {victim.Name}. '{GroupOf(victim.Faction)}' fights back.");
        }

        CallHelp(victim, player, name);
    }

    /// <summary>The nearest of the group run to the one who was struck, also from beyond the reach of a chase.</summary>
    private void CallHelp(NpcAgent victim, Player player, string name)
    {
        string group = GroupOf(victim.Faction);
        Position place = victim.Position;
        IEnumerable<(NpcAgent, float)> members = agents
            .Where(agent => agent.IsAlive && !agent.Mounted && GroupOf(agent.Faction).Equals(group, StringComparison.OrdinalIgnoreCase))
            .Select(agent => (agent, agent.Position.DistanceTo(place).Centimeters));
        Settings settings = Content.Settings;
        foreach (NpcAgent called in ground.Struck(group, name, place, now, members, (float)settings.AlarmRadius, settings.HelpersAtOnce))
        {
            called.Pursuit.Resume(player);
        }
    }

    /// <summary>Where the group fights this player, when the NPC was called there.</summary>
    private Position? GroundFor(NpcAgent agent, Observer observer) => ground.For(agent, GroupOf(agent.Faction), observer.Name, now);

    /// <summary>The NPC starts a fight, e.g. after an insult in a conversation.</summary>
    public void Provoke(NpcAgent agent, Player player)
    {
        Offend(agent, player, Content.Settings.GrudgeHours);
        agent.Pursuit.Hit(player);
        AttackAlone(agent, player);
    }

    private bool StartFight(string faction, string player, TimeSpan grudge)
    {
        string group = GroupOf(faction);
        bool isNew = Social.Offend(group, player, now, TimeSpan.FromSeconds(Content.Settings.FightSeconds), grudge);
        WakeGroup(group);
        return isNew;
    }

    private void AttackAlone(NpcAgent agent, Player player)
    {
        agent.Attackers[player] = now;
        agent.Wake = true;
    }

    private void WakeGroup(string group)
    {
        foreach (NpcAgent agent in agents)
        {
            if (GroupOf(agent.Faction).Equals(group, StringComparison.OrdinalIgnoreCase))
            {
                // People notice one after another, not all in the same instant.
                TimeSpan notices = now + TimeSpan.FromMilliseconds(100 + agent.Random.Next(700));
                agent.NextThink = notices < agent.NextThink ? notices : agent.NextThink;
            }
        }
    }

    /// <summary>
    /// A drawn weapon keeps a fight going. To an enemy of the whole group it is the start of one: nobody warns first.
    /// Somebody who only bears the player a personal grudge attacks alone.
    /// </summary>
    private void WatchWeapons()
    {
        Settings settings = Content.Settings;
        foreach (Observer observer in observers.Values)
        {
            if (!observer.Alive || !observer.Armed || Hidden(observer.Player))
            {
                continue;
            }

            foreach (NpcAgent agent in agents)
            {
                if (!agent.IsAlive || agent.IsFar)
                {
                    continue;
                }

                float distance = agent.Position.DistanceTo(observer.Position).Centimeters;
                if (distance <= Math.Max(settings.FightRadius, settings.ProvokeRadius))
                {
                    NoticeWeapon(agent, observer, distance);
                }
            }
        }
    }

    private void NoticeWeapon(NpcAgent agent, Observer observer, float distance)
    {
        Settings settings = Content.Settings;
        WeaponReaction reaction = Hostility.ToDrawnWeapon(
            AttitudeOf(agent.Faction, observer.Name),
            AttitudeOf(agent, observer.Name),
            AttacksOnSight(agent.Faction));

        if (reaction == WeaponReaction.KeepsFighting)
        {
            if (distance <= settings.FightRadius)
            {
                Social.KeepFighting(GroupOf(agent.Faction), observer.Name, now, TimeSpan.FromSeconds(settings.FightSeconds));
            }

            return;
        }

        if (agent.IsAsleep || distance > settings.ProvokeRadius)
        {
            return;
        }

        if (reaction == WeaponReaction.GroupAttacks)
        {
            StartFight(agent.Faction, observer.Name, TimeSpan.Zero);
        }
        else if (reaction == WeaponReaction.AttacksAlone)
        {
            AttackAlone(agent, observer.Player);
        }
    }

    private bool Hidden(Player player) => Ghosts.Contains(player.Id) || Editing.Contains(player.Id);
}
