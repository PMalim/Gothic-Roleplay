using GothicOnline.Commands;
using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Attacks on farms. While somebody is at home, bandits come from time to time.</summary>
public sealed partial class Gamemode
{
    private static readonly TimeSpan RaidPeriod = TimeSpan.FromSeconds(2);
    /// <summary>Right after the start of the server nobody attacks.</summary>
    private const double FirstRaid = 0.5;

    private readonly Dictionary<string, TimeSpan> raidsFrom = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Shortage> shortages = new(StringComparer.OrdinalIgnoreCase);
    private RaidState? raid;
    private TimeSpan raidsAt;

    private sealed record Shortage(double GoodsLeft, double Prices, TimeSpan Until);

    private sealed class RaidState(string id, Raid definition, TimeSpan endsAt)
    {
        public string Id { get; } = id;
        public Raid Definition { get; } = definition;
        public TimeSpan EndsAt { get; } = endsAt;
        public List<NpcAgent> Attackers { get; } = [];
        public HashSet<PlayerId> Defenders { get; } = [];
        /// <summary>The bodies stay for a while after the fight.</summary>
        public TimeSpan? CleanAt { get; set; }
    }

    private void StartRaids()
    {
        server.Events.CharacterDamaged.Subscribe(e =>
        {
            if (raid is { CleanAt: null } && e.Attacker is Player player && e.Victim is Npc struck
                && director.AgentOf(struck) is { } agent && raid.Attackers.Contains(agent))
            {
                raid.Defenders.Add(player.Id);
            }
        });
        server.Events.Tick.Subscribe(e =>
        {
            if (e.Elapsed >= raidsAt)
            {
                raidsAt = e.Elapsed + RaidPeriod;
                UpdateRaids(e.Elapsed);
            }
        });
    }

    private void UpdateRaids(TimeSpan now)
    {
        if (raid is not null)
        {
            UpdateRaid(raid, now);
            return;
        }

        foreach ((string id, Raid definition) in LifeBook.Raids)
        {
            TimeSpan every = TimeSpan.FromHours(definition.EveryHours);
            if (!raidsFrom.TryGetValue(id, out TimeSpan from))
            {
                raidsFrom[id] = from = now + every * FirstRaid;
            }

            if (now >= from && PlayersOn(definition.Community).Count() >= definition.Players)
            {
                StartRaid(id, definition, now);
                return;
            }
        }
    }

    private IEnumerable<Player> PlayersOn(string community) => server.Players.Where(player =>
        visits.GetValueOrDefault(player.Id)?.Community.Equals(community, StringComparison.OrdinalIgnoreCase) is true
        && player is { IsSpawned: true, IsDead: false });

    private void StartRaid(string id, Raid definition, TimeSpan now)
    {
        raidsFrom[id] = now + TimeSpan.FromHours(definition.EveryHours);
        raid = new RaidState(id, definition, now + TimeSpan.FromMinutes(definition.Minutes));
        int number = 0;
        foreach (string who in definition.Who.SelectMany(who => Enumerable.Repeat(who.Key, who.Value)))
        {
            if (director.Content.Khorinis.Find(who) is not { } resident)
            {
                continue;
            }

            double angle = number * 2.4;
            float distance = 90 * MathF.Sqrt(number++);
            NpcAgent attacker = director.Summon(resident, new Position(
                definition.Place.X + (float)Math.Sin(angle) * distance,
                definition.Place.Y,
                definition.Place.Z + (float)Math.Cos(angle) * distance));
            attacker.StaysDead = true;
            raid.Attackers.Add(attacker);
        }

        server.Log($"Raid: {id}, {raid.Attackers.Count} attackers.");
        Announce(definition.Community, definition.StartText);
    }

    private void UpdateRaid(RaidState state, TimeSpan now)
    {
        if (state.CleanAt is { } cleanAt)
        {
            if (now >= cleanAt)
            {
                Dismiss(state);
                raid = null;
            }

            return;
        }

        bool isWon = state.Attackers.TrueForAll(attacker => attacker.State == AgentState.Dead || !director.Agents.Contains(attacker));
        if (isWon)
        {
            WinRaid(state);
            state.CleanAt = now + BeastPacks.BodyStays;
        }
        else if (now >= state.EndsAt)
        {
            Raid lost = state.Definition;
            shortages[lost.Community] = new Shortage(lost.GoodsLeft, lost.Prices, now + TimeSpan.FromHours(lost.ShortageHours));
            Announce(lost.Community, lost.LostText);
            server.Log($"Raid: {state.Id} lost.");
            Dismiss(state);
            raid = null;
        }
    }

    private void WinRaid(RaidState state)
    {
        Raid won = state.Definition;
        Announce(won.Community, won.WonText);
        server.Log($"Raid: {state.Id} driven off, defenders: {state.Defenders.Count}.");
        foreach (Player player in server.Players.Where(player => state.Defenders.Contains(player.Id)).ToArray())
        {
            if (!TryCharacter(player, out PlayerCharacter? character))
            {
                continue;
            }

            using var _ = causes.Begin("raid", state.Id);
            if (won.Gold > 0)
            {
                GiveItem(player, Gold, won.Gold);
                Notify(player, Tr($"You get: {TitleOf(Gold)} x{won.Gold}"));
            }

            // Dialogues can ask for it with the requirement "fact".
            character.Memory.Remember($"raid:{state.Id}", character.Memory.Recall($"raid:{state.Id}") + 1, DateTimeOffset.UtcNow);
            GainReputation(character, won.Community, won.Reputation);
            Earn(player, won.Experience);
            SavePlayer(player, character);
        }
    }

    private void Dismiss(RaidState state)
    {
        foreach (NpcAgent attacker in state.Attackers.Where(director.Agents.Contains))
        {
            director.Despawn(attacker);
        }
    }

    private void Announce(string community, string text)
    {
        if (text.Length == 0)
        {
            return;
        }

        foreach (Player player in PlayersOn(community))
        {
            player.SendMessage(ColorRgb.Gold, text);
            Notify(player, text);
        }
    }

    private Shortage? ShortageOf(string community) =>
        shortages.TryGetValue(community, out Shortage? shortage) && server.Clock.Elapsed < shortage.Until ? shortage : null;

    [Command("raid", Permission = Accounts.AdminList.Permission, Description = "starts a raid now: /raid <id from life.json>")]
    private string Raid(Player caller, string? id = null)
    {
        if (id is null || !LifeBook.Raids.TryGetValue(id, out Raid? definition))
        {
            return Tr("Raids: ") + string.Join(", ", LifeBook.Raids.Keys);
        }

        if (raid is not null)
        {
            return Tr("One raid is still going on.");
        }

        StartRaid(id, definition, server.Clock.Elapsed);
        return Tr($"The raid has started: {definition.Name}.");
    }
}
