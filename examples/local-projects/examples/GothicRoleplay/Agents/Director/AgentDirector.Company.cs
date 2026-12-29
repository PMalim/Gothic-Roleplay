using GothicRoleplay.Characters.Day;

namespace GothicRoleplay.Agents;

/// <summary>Company: greetings for players and small talk between NPCs.</summary>
public sealed partial class AgentDirector
{
    private const float SameFloor = 200;
    private const float CompanyRange = 450;
    private static readonly TimeSpan AnswerAfter = TimeSpan.FromSeconds(3.5);
    private static readonly TimeSpan AnswerLasts = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan PauseInCompany = TimeSpan.FromSeconds(20);

    private readonly Greetings greetings = new();
    private readonly List<(NpcAgent Who, NpcAgent To, TimeSpan At)> answers = [];

    /// <summary>Whom this character wants to greet now; null: nobody.</summary>
    /// <param name="isResting">About somebody who sits or lies: they only speak, without getting up.</param>
    public Player? SomeoneToGreet(NpcAgent agent, bool isResting)
    {
        if (observers.Count == 0 || !agent.Hosted || agent.IsAsleep || agent.InCombat || agent.Board.Has(DialogueKey)
            || DayThings.IsResting(agent.Mob, agent.Posture) != isResting)
        {
            return null;
        }

        GreetingRules rules = Content.Settings.Greetings;
        foreach (Observer observer in observers.Values)
        {
            if (observer.Alive && !observer.Armed && !Hidden(observer.Player)
                && IsClose(agent.Position, observer.Position, rules.Radius)
                && greetings.MayGreet(agent.Key, observer.Name, now, rules)
                && AttitudeOf(agent, observer.Name) == Attitude.Friend)
            {
                return observer.Player;
            }
        }

        return null;
    }

    public void Greeted(NpcAgent agent, Player player) => greetings.Greeted(agent.Key, SafeName(player), now);

    /// <summary>One of its own nearby to exchange a word with; null: nobody is free.</summary>
    public NpcAgent? FindCompany(NpcAgent agent)
    {
        if (!agent.Hosted || now < agent.SilentUntil)
        {
            return null;
        }

        NpcAgent? nearest = null;
        float best = CompanyRange;
        neighbours.Collect(agent.Position, CompanyRange + MovedSinceScan, nearby);
        foreach (NpcAgent other in nearby)
        {
            float distance = other.Position.DistanceTo(agent.Position).Centimeters;
            if (other != agent && distance < best && IsFreeToTalk(other) && !other.Spec.Resident.IsBeast
                && IsClose(agent.Position, other.Position, CompanyRange)
                && (other.Faction == agent.Faction || RelationOf(agent, other.Faction) == Relation.Friend))
            {
                nearest = other;
                best = distance;
            }
        }

        return nearest;
    }

    /// <summary>The one spoken to answers after a moment, then both stay silent for a while.</summary>
    public void ExpectAnswer(NpcAgent asked, NpcAgent speaker)
    {
        answers.Add((asked, speaker, now + AnswerAfter));
        asked.SilentUntil = speaker.SilentUntil = now + PauseInCompany;
    }

    private void GiveAnswers()
    {
        for (int i = answers.Count - 1; i >= 0; i--)
        {
            (NpcAgent who, NpcAgent to, TimeSpan at) = answers[i];
            if (now < at)
            {
                continue;
            }

            answers.RemoveAt(i);
            List<string> lines = Content.Settings.SmallTalk;
            if (lines.Count > 0 && to.IsAlive && who.IsAlive && who.Hosted && !who.IsAsleep && !who.InCombat && !who.Board.Has(DialogueKey)
                && IsClose(who.Position, to.Position, CompanyRange * 2))
            {
                Say(who, lines[who.Random.Next(lines.Count)], AnswerLasts);
            }
        }
    }

    private bool IsFreeToTalk(NpcAgent agent) =>
        agent.IsAlive && agent.Hosted && !agent.IsAsleep && !agent.InCombat && now >= agent.SilentUntil && !agent.Board.Has(DialogueKey);

    private static bool IsClose(Position a, Position b, double centimeters) =>
        Math.Abs(a.Y - b.Y) <= SameFloor && a.DistanceTo(b).Centimeters <= centimeters;
}
