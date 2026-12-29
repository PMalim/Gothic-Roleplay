using System.Diagnostics.CodeAnalysis;
using GothicOnline.Network;
using GothicRoleplay.Items;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>
/// Crafting: the player uses a station (an anvil, an alchemy table), sees the recipes they know and picks what to make. The
/// server checks the recipe, the place and the ingredients, and takes them only when a piece is ready.
/// </summary>
public sealed partial class Gamemode
{
    private const int CraftLimit = 20;

    private static readonly PacketLimits CraftLimits = new(maximumBytes: 128, messagesPerSecond: 5);

    private void StartCrafting()
    {
        server.Network.Register<CraftStationsMessage>();
        server.Network.Register<CraftMessage>();
        server.Network.Register<CraftProgressMessage>();
        server.Network.On<CraftOpenMessage>((player, message) => OpenStation(player, message.Scheme), CraftLimits);
        server.Network.On<CraftRequestMessage>(Craft, CraftLimits);
    }

    private void SendStations(Player player) => server.Network.Send(player, new CraftStationsMessage(
        [.. director.Content.Items.Stations.Values.SelectMany(station => station.Schemes).Select(scheme => scheme.ToUpperInvariant())]));

    private IReadOnlySet<string> RecipesOf(Player player) =>
        TryCharacter(player, out PlayerCharacter? character) ? character.Recipes : new HashSet<string>();

    /// <summary>A station is a thing of the world the game can use, or a place from life.json, e.g. a campfire.</summary>
    private bool IsAtStation(Player player, string id) =>
        player.World.Value.Equals(director.Content.Settings.World, StringComparison.OrdinalIgnoreCase)
        && (director.Content.Items.Stations[id].Schemes.Exists(scheme => director.Content.Stations.IsNear(scheme, player.Position))
            || LifeBook.Spots.Values.Any(spot => spot.Station.Equals(id, StringComparison.OrdinalIgnoreCase) && IsAt(player, spot)));

    private bool CanWork(Player player, [NotNullWhen(true)] out PlayerSheet? sheet) =>
        sheets.TryGetValue(player.Id, out sheet) && player.IsSpawned && !player.IsDead;

    private void OpenStation(Player player, string scheme)
    {
        if (!CanWork(player, out PlayerSheet? sheet))
        {
            return;
        }

        if (StopsWork(player, sheet))
        {
            return;
        }

        if (director.Content.Items.StationOf(scheme) is not { } id)
        {
            return;
        }

        if (!IsAtStation(player, id))
        {
            Notify(player, Tr("Come closer."));
            return;
        }

        SendCraft(player, id);
    }

    /// <summary>Using the station again puts the work away.</summary>
    /// <returns>Whether the player was busy.</returns>
    private bool StopsWork(Player player, PlayerSheet sheet)
    {
        if (sheet.Use is not { } use)
        {
            return false;
        }

        if (use.Order is not null && use.Abandon(server.Clock.Elapsed))
        {
            PlayUse(player, use, server.Clock.Elapsed);
        }

        return true;
    }

    private void SendCraft(Player player, string stationId)
    {
        ItemBook book = director.Content.Items;
        ItemLedger? ledger = ledgers.GetValueOrDefault(player.Id);
        IReadOnlySet<string> known = RecipesOf(player);
        KeyValuePair<string, RecipeDefinition>[] here = [.. book.Recipes
            .Where(recipe => recipe.Value.Station.Equals(stationId, StringComparison.OrdinalIgnoreCase))];
        KeyValuePair<string, RecipeDefinition>[] recipes = [.. here
            .Where(recipe => known.Contains(recipe.Key))
            .OrderBy(recipe => recipe.Value.Name, StringComparer.CurrentCulture)];

        string Need(KeyValuePair<string, int> need) =>
            $"{need.Key.ToUpperInvariant()}|{TitleOf(need.Key)}|{need.Value}|{ledger?.AmountOf(need.Key) ?? 0}";

        server.Network.Send(player, new CraftMessage(
            book.Stations[stationId].Name,
            here.Length - recipes.Length,
            [.. recipes.Select(recipe => recipe.Key)],
            [.. recipes.Select(recipe => recipe.Value.Item.ToUpperInvariant())],
            [.. recipes.Select(recipe => recipe.Value.Name)],
            [.. recipes.Select(recipe => recipe.Value.Amount)],
            [.. recipes.Select(recipe => (int)(recipe.Value.Seconds * 1000))],
            [.. recipes.Select(recipe => string.Join('\n', recipe.Value.Needs.Select(Need)))],
            [.. recipes.Select(recipe => MissingAttribute(player, recipe.Value.Requires) ?? "")]));
    }
}
