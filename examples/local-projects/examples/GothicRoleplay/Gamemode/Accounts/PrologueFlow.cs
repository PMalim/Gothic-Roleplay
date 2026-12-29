using GothicRoleplay.Accounts;
using GothicRoleplay.Generation;
using GothicRoleplay.Items;
using GothicRoleplay.Persistence.Accounts;
using GothicRoleplay.Players;
using GothicRoleplay.Prologue;

namespace GothicRoleplay;

/// <summary>
/// The first scene of a new character. The player is still in the lobby, so in their own virtual world and invisible to NPCs;
/// the scene itself is played by the client. Leaving in the middle saves nothing, so the scene starts again next time.
/// </summary>
public sealed partial class Gamemode
{
    private OriginPerks PerksOf(Player player) =>
        TryCharacter(player, out PlayerCharacter? character) ? director.Content.Prologue.PerksOf(character.Home) : OriginPerks.None;

    private string? EnterPrologue(Player player, LobbySession session, OwnedCharacter owned, PlayerRecord record)
    {
        // Also keeps the name for the moment of entering the world.
        player.Name = owned.Name;
        if (player.Name != owned.Name)
        {
            return Tr("Somebody on the server is using this name now.");
        }

        StopPrologue(player, session);
        PrologueBook book = director.Content.Prologue;
        bool isFemale = owned.Look!.IsFemale;
        string clothes = book.Scene.Clothes.Item.Length > 0 ? StartKit.For(book.Scene.Clothes, isFemale) : "";
        session.Prologue = new RunningPrologue(owned, record, [.. book.Homes.Keys], [.. book.Callings.Keys], clothes);

        ShowLook(player, owned.Look);
        if (clothes.Length > 0)
        {
            player.Inventory.Give(new ItemInstance(clothes), 1);
            player.Inventory.Equip(new ItemInstance(clothes));
        }

        server.Network.Send(player, DescribePrologue(book, isFemale));
        server.Log($"Prologue: {owned.Name} begins.");
        return null;
    }

    private PrologueMessage DescribePrologue(PrologueBook book, bool isFemale)
    {
        Settings settings = director.Content.Settings;
        string Guild(string id) => settings.Guilds.GetValueOrDefault(id)?.Label ?? "";
        string Community(string id) => settings.Communities.GetValueOrDefault(id)?.Label ?? id;
        string Recipe(string id) => director.Content.Items.Recipes.GetValueOrDefault(id)?.Name ?? id;
        HomeDefinition[] homes = [.. book.Homes.Values];
        CallingDefinition[] callings = [.. book.Callings.Values];
        return new PrologueMessage(
            book.Scene.Captain,
            [.. book.Scene.Greeting],
            book.Scene.AskHome,
            [.. homes.Select(home => home.Player)],
            [.. homes.Select(home => home.Reply)],
            [.. homes.Select(home => OriginText.Of(home, Guild(home.Guild), Community))],
            book.Scene.AskCalling,
            [.. callings.Select(calling => calling.Player)],
            [.. callings.Select(calling => calling.Reply)],
            [.. callings.Select(calling => OriginText.Of(calling, isFemale, TitleOf, Recipe))],
            [.. book.Scene.Farewell]);
    }

    private void FinishPrologue(Player player, PrologueDoneMessage message)
    {
        if (!TryLobby(player, out LobbySession? session) || session.Prologue is not { } played)
        {
            return;
        }

        PrologueBook book = director.Content.Prologue;
        string homeId = played.Homes.ElementAtOrDefault(message.Home) ?? "";
        string callingId = played.Callings.ElementAtOrDefault(message.Calling) ?? "";
        StopPrologue(player, session);
        string? problem = book.HomeOf(homeId) is { } home && book.CallingOf(callingId) is { } calling
            ? EnterWorld(player, session, played.Owned, played.Record, new Origin(homeId, home, callingId, calling))
            // Somebody removed the answer in the panel during the scene.
            : EnterPrologue(player, session, played.Owned, played.Record);
        if (problem is not null)
        {
            ShowLogin(player);
        }
    }

    private static void StopPrologue(Player player, LobbySession session)
    {
        if (session.Prologue is { Clothes.Length: > 0 } played)
        {
            player.Inventory.Remove(new ItemInstance(played.Clothes), 1);
        }

        session.Prologue = null;
    }

    /// <summary>Everything the answers give: items, guild, reputation, attributes, recipes and the place.</summary>
    private void TakeOrigin(Player player, PlayerCharacter character, Origin origin)
    {
        character.Home = origin.HomeId;
        character.Calling = origin.CallingId;
        TakeInventory(player, character, StartKit.Of(origin.Calling.Items, character.Look?.IsFemale ?? false));
        if (origin.Home.Guild.Length > 0)
        {
            director.Guilds[character.Nickname] = origin.Home.Guild;
            NoteGuild(character, origin.Home.Guild);
        }

        foreach ((string community, int reputation) in origin.Home.Reputation)
        {
            character.Relations.SetReputation(community, reputation);
        }

        foreach ((PlayerAttribute attribute, int amount) in origin.Home.Raise.Concat(origin.Calling.Raise))
        {
            character.Raise(attribute, amount);
        }

        ApplyAttributes(player);
        player.Health = player.MaxHealth;
        player.Mana = player.MaxMana;
        foreach (string recipe in origin.Calling.Recipes)
        {
            character.Learn(recipe);
        }

        // Dialogues can ask about it like about any other fact.
        DateTimeOffset now = DateTimeOffset.Now;
        character.Memory.Remember(PrologueBook.HomeFact(origin.HomeId), 1, now);
        character.Memory.Remember(PrologueBook.CallingFact(origin.CallingId), 1, now);

        if (origin.Home.Arrival is { } arrival)
        {
            player.Position = arrival.ToPosition();
            player.SetAngle(new Angle(arrival.Angle), false);
        }

        SavePlayer(player, character);
        server.Log($"Prologue: {character.Nickname} comes from '{origin.HomeId}' and is '{origin.CallingId}'.");
    }
}
