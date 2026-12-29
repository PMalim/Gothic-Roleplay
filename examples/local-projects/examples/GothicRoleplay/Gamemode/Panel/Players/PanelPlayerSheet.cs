using GothicRoleplay.Items;
using GothicRoleplay.Life;
using GothicRoleplay.Panel.Players;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Panel: everything known about one character, whether the player is on the server or not.</summary>
public sealed partial class Gamemode
{
    /// <param name="player">Null: the player is away, so there is no body to read.</param>
    private object DescribePlayer(EditedPlayer edited, Player? player)
    {
        PlayerCharacter character = edited.Character;
        return new
        {
            key = character.Key,
            name = character.Nickname,
            id = player?.Id.Value,
            isOnline = player is not null,
            isLoaded = character.IsLoaded,
            body = player is null ? null : DescribeBody(player, character),
            guild = edited.Guild,
            company = companies.Of(character.Key)?.Name ?? "",
            character.PlaySeconds,
            character.Description,
            home = NameOfHome(character),
            calling = NameOfCalling(character),
            hasItems = edited.HasItems,
            items = edited.Items.Items.Select(item => new { id = item.ToUpperInvariant(), name = TitleOf(item), amount = edited.Items.AmountOf(item) }).OrderBy(item => item.name, StringComparer.CurrentCulture),
            gear = character.Gear.Values.Select(item => item.ToUpperInvariant()).Distinct(),
            attributes = PlayerAttributes.All.Select(attribute => new
            {
                id = attribute.ToString(),
                name = PlayerAttributes.NameOf(attribute),
                raised = character.Raised.GetValueOrDefault(attribute),
                value = player is null ? (int?)null : ReadAttribute(player, attribute),
            }),
            recipes = character.Recipes,
            communities = director.Content.Settings.Communities.Select(place => new
            {
                id = place.Key,
                place.Value.Label,
                reputation = character.Relations.ReputationIn(place.Key),
                hasVendetta = character.Relations.HasVendetta(place.Key),
                attitude = player is null ? "" : Name(director.StandingIn(place.Key, player.Name).Attitude),
            }),
            npcs = character.Relations.Npcs.OrderBy(bond => bond.Name).Select(bond => new { bond.Key, bond.Name, bond.Label, bond.Affinity, bond.Talks, bond.Hits, bond.Kills }),
            people = character.People.Values.OrderBy(person => person.Name).Select(person => new { person.Key, person.Name, person.Relation, person.Note }),
            missions = character.Missions.Save().Select(mission => new { id = mission.Key, title = Book.Find(mission.Key)?.Title ?? mission.Key, isDone = mission.Value }),
            memory = character.Memory.Entries.OrderBy(entry => entry.Fact).Select(entry => new { entry.Fact, entry.Value, entry.ChangedAt }),
            life = DescribeLife(LifeOf(character)),
        };
    }

    private object DescribeBody(Player player, PlayerCharacter character) => new
    {
        address = player.IpAddress,
        health = player.Health,
        maxHealth = player.MaxHealth,
        mana = player.Mana,
        maxMana = player.MaxMana,
        stamina = Math.Round(StaminaOf(character).Value),
        maxStamina = MaxStaminaOf(player),
        instance = player.Instance.Value,
        x = player.Position.X,
        y = player.Position.Y,
        z = player.Position.Z,
    };

    private object DescribeLife(PlayerLife life)
    {
        LevelRules levels = LifeBook.Rules.Levels;
        DateTimeOffset now = DateTimeOffset.UtcNow;
        return new
        {
            life.Level,
            life.Experience,
            nextLevel = levels.ExperienceFor(life.Level + 1),
            life.Points,
            food = Math.Round(life.Food),
            wound = life.MinutesOf(PlayerLife.Wound),
            fever = life.MinutesOf(PlayerLife.Fever),
            life.Sentence,
            life.Fines,
            life.Wages,
            life.Horse,
            rooms = LifeBook.Rooms.Select(room => new { name = room.Value.Name, until = life.RentedUntil(room.Key, now) }).Where(room => room.until is not null),
        };
    }

    private string NameOfHome(PlayerCharacter character) =>
        character.Home is { Length: > 0 } home ? director.Content.Prologue.HomeOf(home)?.Player ?? home : "";

    private string NameOfCalling(PlayerCharacter character) =>
        character.Calling is { Length: > 0 } calling ? director.Content.Prologue.CallingOf(calling)?.Player ?? calling : "";
}
