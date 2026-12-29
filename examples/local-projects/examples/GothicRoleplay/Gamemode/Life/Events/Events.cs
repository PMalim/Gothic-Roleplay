using GothicOnline.Commands;
using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Fairs, hunts and tournaments: one at a time, started by the server.</summary>
public sealed partial class Gamemode
{
    private static readonly TimeSpan EventPeriod = TimeSpan.FromSeconds(1);
    private const double FirstEvent = 0.5;

    private readonly Dictionary<string, TimeSpan> eventsFrom = new(StringComparer.OrdinalIgnoreCase);
    private EventState? happening;
    private TimeSpan eventsAt;

    private sealed class EventState(string id, TownEvent definition, TimeSpan endsAt)
    {
        public string Id { get; } = id;
        public TownEvent Definition { get; } = definition;
        public TimeSpan EndsAt { get; } = endsAt;
        /// <summary>Hunters and their points, or those who signed up: key of the player → name.</summary>
        public Dictionary<string, int> Points { get; } = [];
        public Dictionary<string, string> Names { get; } = [];
        public Bracket? Bracket { get; set; }
        /// <summary>While two fight: the end of the bout. Otherwise the start of the next one.</summary>
        public TimeSpan BoutAt { get; set; }
        public bool IsFighting { get; set; }
    }

    private void StartEvents()
    {
        server.Events.Tick.Subscribe(e =>
        {
            if (e.Elapsed >= eventsAt)
            {
                eventsAt = e.Elapsed + EventPeriod;
                UpdateEvents(e.Elapsed);
            }
        });
        StartBouts();
    }

    private void UpdateEvents(TimeSpan now)
    {
        if (happening is { } state)
        {
            if (state.Bracket is not null)
            {
                UpdateTournament(state, now);
            }
            else if (now >= state.EndsAt)
            {
                EndEvent(state, now);
            }

            return;
        }

        foreach ((string id, TownEvent definition) in LifeBook.Events)
        {
            TimeSpan every = TimeSpan.FromHours(definition.EveryHours);
            if (!eventsFrom.TryGetValue(id, out TimeSpan from))
            {
                eventsFrom[id] = from = now + every * FirstEvent;
            }

            if (now >= from && characters.Count >= definition.Players)
            {
                StartEvent(id, definition, now);
                return;
            }
        }
    }

    private void StartEvent(string id, TownEvent definition, TimeSpan now)
    {
        eventsFrom[id] = now + TimeSpan.FromHours(definition.EveryHours);
        happening = new EventState(id, definition, now + TimeSpan.FromMinutes(definition.Minutes));
        server.Log($"Event: {id} starts.");
        TellEverybody(definition.StartText);
    }

    private void EndEvent(EventState state, TimeSpan now)
    {
        if (state.Definition.Kind == EventKind.Tournament && state.Names.Count >= 2)
        {
            state.Bracket = new Bracket(state.Names.Keys.OrderBy(_ => Random.Shared.Next()));
            state.BoutAt = now;
            return;
        }

        happening = null;
        server.Log($"Event: {state.Id} ends.");
        TellEverybody(state.Definition.EndText);
        if (state.Definition.Kind == EventKind.Tournament)
        {
            TellEverybody(Tr("Too few people signed up for the tournament."));
        }
        else
        {
            GivePrizes(state, [.. state.Points.OrderByDescending(entry => entry.Value).Select(entry => entry.Key)]);
        }
    }

    private void CountHunt(Player hunter, int points)
    {
        if (happening is { Definition.Kind: EventKind.Hunt } state && TryCharacter(hunter, out PlayerCharacter? character))
        {
            state.Points[character.Key] = state.Points.GetValueOrDefault(character.Key) + points;
            state.Names[character.Key] = character.Nickname;
            Notify(hunter, Tr($"{state.Definition.Name}: {state.Points[character.Key]} points."));
        }
    }

    /// <param name="places">From the best.</param>
    private void GivePrizes(EventState state, IReadOnlyList<string> places)
    {
        for (int place = 0; place < Math.Min(3, places.Count); place++)
        {
            string key = places[place];
            string name = state.Names[key];
            int gold = state.Definition.PrizeFor(place);
            TellEverybody(Tr($"{state.Definition.Name}, place {place + 1}: {name}. Prize: {gold} gold."));
            Player? winner = server.Players.FirstOrDefault(player => identityKeys.GetValueOrDefault(player.Id) == key);
            if (winner is null || !TryCharacter(winner, out PlayerCharacter? character))
            {
                Write(key, state.Definition.Name, Tr("Your prize."), gold);
                continue;
            }

            using var _ = causes.Begin("event", state.Id);
            if (gold > 0)
            {
                GiveItem(winner, Gold, gold);
            }

            Earn(winner, state.Definition.Experience >> place);
            SavePlayer(winner, character);
        }
    }

    private void TellEverybody(string text)
    {
        if (text.Length == 0)
        {
            return;
        }

        foreach (Player player in server.Players.Where(player => characters.ContainsKey(player.Id)))
        {
            player.SendMessage(ColorRgb.Gold, text);
            Notify(player, text);
        }
    }

    /// <summary>A fair makes everything cheaper.</summary>
    private double EventPrices(string community) =>
        happening?.Definition is { Kind: EventKind.Fair } fair && community.Length > 0 && fair.Community.Equals(community, StringComparison.OrdinalIgnoreCase) ? fair.Prices : 1;

    [Command("event", Permission = Accounts.AdminList.Permission, Description = "starts an event now: /event <id from life.json>, or ends the present one: /event end")]
    private string StartEvent(Player caller, string? id = null)
    {
        if (id == "end" && happening is not null)
        {
            happening = null;
            return Tr("The event is over.");
        }

        if (id is null || !LifeBook.Events.TryGetValue(id, out TownEvent? definition))
        {
            return Tr("Events: ") + string.Join(", ", LifeBook.Events.Keys);
        }

        if (happening is not null)
        {
            return Tr("One event is still going on. /event end");
        }

        StartEvent(id, definition, server.Clock.Elapsed);
        return Tr($"The event has started: {definition.Name}.");
    }
}
