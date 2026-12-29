using GothicOnline.Network;
using GothicRoleplay.Items;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>The window of the own character (key B) and descriptions that players read about each other.</summary>
public sealed partial class Gamemode
{
    private const float DescriptionRange = 2000;

    private static readonly PacketLimits DescriptionLimits = new(maximumBytes: 2048, messagesPerSecond: 2);

    private void StartCharacterWindow()
    {
        server.Network.Register<CharacterMessage>();
        server.Network.Register<DescriptionMessage>();
        server.Network.On<CharacterRequestMessage>((player, _) => SendCharacter(player), RequestLimits);
        server.Network.On<DescriptionRequestMessage>((player, message) => ShowDescription(player, message.Player), RequestLimits);
        server.Network.On<DescriptionSaveMessage>((player, message) => SaveDescription(player, message.Text), DescriptionLimits);
    }

    private void SendCharacter(Player player)
    {
        if (!TryCharacter(player, out PlayerCharacter? character))
        {
            return;
        }

        character.CountTime(server.Clock.Elapsed);
        ItemBook book = director.Content.Items;
        RecipeDefinition[] recipes = [.. book.Recipes
            .Where(recipe => character.Recipes.Contains(recipe.Key))
            .Select(recipe => recipe.Value)
            .OrderBy(recipe => book.Stations[recipe.Station].Name, StringComparer.CurrentCulture)
            .ThenBy(recipe => recipe.Name, StringComparer.CurrentCulture)];

        server.Network.Send(player, new CharacterMessage(
            character.Description,
            director.Content.Settings.Guilds.GetValueOrDefault(director.GuildOf(character.Nickname))?.Label ?? "",
            director.Content.Prologue.HomeOf(character.Home)?.Name ?? "",
            director.Content.Prologue.CallingOf(character.Calling)?.Name ?? "",
            [.. director.Content.Prologue.PerksOf(character.Home).Lines()],
            (int)(character.PlaySeconds / 60),
            book.Recipes.Count - recipes.Length,
            [.. recipes.Select(recipe => recipe.Name)],
            [.. recipes.Select(recipe => recipe.Item.ToUpperInvariant())],
            [.. recipes.Select(recipe => recipe.Amount)],
            [.. recipes.Select(recipe => book.Stations[recipe.Station].Name)],
            [.. recipes.Select(recipe => string.Join(", ", recipe.Needs.Select(need => $"{TitleOf(need.Key)} x{need.Value}")))]));
    }

    private void SaveDescription(Player player, string text)
    {
        if (!TryCharacter(player, out PlayerCharacter? character) || !character.IsLoaded)
        {
            Notify(player, Tr("The description was not saved. Try again in a moment."));
            return;
        }

        character.Description = PlainText.CleanLines(text, PlayerCharacter.DescriptionLength, PlayerCharacter.DescriptionLines);
        SavePlayer(player, character);
        server.Network.Send(player, new DescriptionMessage(player.Id.Value, character.Description));
    }

    private void ShowDescription(Player reader, int about)
    {
        Player? other = server.Players.FirstOrDefault(player => player.Id.Value == about);
        if (other is null || other.Id == reader.Id || !TryCharacter(other, out PlayerCharacter? character))
        {
            return;
        }

        if (!CanHear(reader, other, DescriptionRange))
        {
            Notify(reader, Tr("Come closer."));
            return;
        }

        server.Network.Send(reader, new DescriptionMessage(about, character.Description));
    }
}
