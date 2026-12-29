using GothicOnline.Network;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Relations of a player with the world: the passing of time and the window in the menu.</summary>
public sealed partial class Gamemode
{
    private const int ShownNpcs = 60;
    private const int ShownPeople = 60;

    private static readonly TimeSpan RecoverPeriod = TimeSpan.FromSeconds(30);
    private static readonly PacketLimits RequestLimits = new(maximumBytes: 16, messagesPerSecond: 4);

    private TimeSpan recoveredAt;

    private void StartRelations()
    {
        recoveredAt = server.Clock.Elapsed;
        server.Network.Register<RelationsMessage>();
        server.Network.On<RelationsRequestMessage>((player, _) => SendRelations(player), RequestLimits);
        server.Events.Tick.Subscribe(e => RecoverRelations(e.Elapsed));
    }

    private void RecoverRelations(TimeSpan now)
    {
        TimeSpan passed = now - recoveredAt;
        if (passed < RecoverPeriod)
        {
            return;
        }

        recoveredAt = now;
        foreach (PlayerCharacter character in characters.Values)
        {
            character.Relations.Recover(director.HoursIn(passed), director.Content.Settings.Relations);
        }
    }

    private void SendRelations(Player player)
    {
        if (!TryCharacter(player, out PlayerCharacter? character))
        {
            return;
        }

        Settings settings = director.Content.Settings;
        KeyValuePair<string, CommunityDef>[] places = [.. settings.Communities];
        Standing[] standings = [.. places.Select(place => director.StandingIn(place.Key, character.Nickname))];

        NpcBond[] npcs = [.. character.Relations.Npcs.OrderByDescending(bond => bond.Affinity).Take(ShownNpcs)];
        int[] npcScores = [.. npcs.Select(bond => NpcScore(bond, character))];
        Attitude[] npcAttitudes = [.. npcs.Select((bond, i) => NpcAttitude(bond, npcScores[i], character))];

        KnownPerson[] people = [.. character.People.Values.OrderBy(person => person.Name, StringComparer.CurrentCultureIgnoreCase).Take(ShownPeople)];

        server.Network.Send(player, new RelationsMessage(
            settings.Guilds.GetValueOrDefault(director.GuildOf(character.Nickname))?.Label ?? "",
            [.. places.Select(place => place.Value.Label)],
            [.. places.Select(place => place.Value.Kind)],
            [.. standings.Select(standing => (short)standing.Score)],
            [.. standings.Select(standing => Name(standing.Attitude))],
            [.. npcs.Select(bond => bond.Name)],
            [.. npcs.Select(bond => bond.Label)],
            [.. npcs.Select(bond => settings.Communities.GetValueOrDefault(bond.Community)?.Label ?? "")],
            [.. npcScores.Select(Shown)],
            [.. npcAttitudes.Select(Name)],
            [.. people.Select(person => person.Name)],
            [.. people.Select(person => person.Relation)],
            [.. people.Select(person => person.Note)]));
    }

    private int NpcScore(NpcBond bond, PlayerCharacter character) =>
        AgentWith(bond.Key) is { } agent
            ? director.ScoreOf(agent, character.Nickname)
            : bond.Affinity + director.StandingIn(bond.Community, character.Nickname).Score;

    private Attitude NpcAttitude(NpcBond bond, int score, PlayerCharacter character) =>
        AgentWith(bond.Key) is { } agent
            ? director.AttitudeOf(agent, character.Nickname)
            : director.Content.Settings.Relations.AttitudeFor(score);

    private NpcAgent? AgentWith(string key) => director.Agents.FirstOrDefault(agent => agent.Key == key);

    private static short Shown(int score) => (short)Math.Clamp(score, -RelationRules.Limit, RelationRules.Limit);

    private static string Name(Attitude attitude) => attitude.ToString().ToLowerInvariant();
}
