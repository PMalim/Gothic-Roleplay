using GothicRoleplay.Items;
using GothicRoleplay.Items.Gear;

namespace GothicRoleplay;

/// <summary>Item descriptions from items.json for the client.</summary>
public sealed partial class Gamemode
{
    private const int CatalogPart = 40;

    private void SendCatalog(Player player)
    {
        SendStations(player);
        ItemBook book = director.Content.Items;
        bool isFirst = true;
        foreach (KeyValuePair<string, ItemDefinition>[] part in book.Items.OrderBy(item => item.Key, StringComparer.Ordinal).Chunk(CatalogPart))
        {
            server.Network.Send(player, new ItemCatalogMessage(
                isFirst,
                [.. part.Select(item => item.Key.ToUpperInvariant())],
                [.. part.Select(item => item.Value.Name ?? "")],
                [.. part.Select(item => string.Join('\n', LinesOf(item.Key, item.Value)))],
                [.. part.Select(item => Restores<HealthEffect>(item.Value, player.MaxHealth, effect => (effect.Amount, effect.Percent)))],
                [.. part.Select(item => Restores<ManaEffect>(item.Value, player.MaxMana, effect => (effect.Amount, effect.Percent)))],
                [.. part.Select(item => item.Value.DoesSomething)],
                [.. part.Select(item => item.Value.Value ?? -1)]));
            isFirst = false;
        }

        SendGear(player);
    }

    private void SendGear(Player player)
    {
        ChangedGear[][] parts = [.. director.Content.Gear.All.Chunk(CatalogPart)];
        for (int i = 0; i < Math.Max(1, parts.Length); i++)
        {
            ChangedGear[] part = parts.ElementAtOrDefault(i) ?? [];
            server.Network.Send(player, new GearMessage(
                i == 0,
                [.. part.Select(gear => gear.Item.ToUpperInvariant())],
                [.. part.Select(gear => gear.Ours.Damage ?? 0)],
                [.. part.Select(gear => gear.Ours.Against(DamageKind.Edge))],
                [.. part.Select(gear => string.Join(';', gear.Ours.Requires.Where(need => need.Value > 0).Select(need => $"{(int)need.Key}:{need.Value}")))],
                [.. part.Select(gear => gear.Ours.ManaSymbol ?? "")],
                [.. part.Select(gear => gear.Ours.Mana ?? 0)]));
        }
    }

    private IReadOnlyList<string> LinesOf(string item, ItemDefinition definition) =>
        director.Content.Gear.Find(item) is { } gear
            ? GearText.Lines(gear.Ours, ItemInfoOf(item)?.Facts ?? [])
            : definition.Describe(director.Content.Items);

    /// <summary>How much health or mana an item gives; the client picks the potion under a key by it.</summary>
    private static int Restores<T>(ItemDefinition definition, int maximum, Func<T, (int Amount, double Percent)> read) where T : ItemEffect =>
        definition.Effects.OfType<T>().Sum(effect => read(effect).Amount + (int)(read(effect).Percent * maximum / 100));

    private string TitleOf(string item) => director.Content.Items.Find(item)?.Name ?? ItemInfoOf(item)?.Name ?? item;
}
