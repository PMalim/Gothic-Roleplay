using GothicOnline.Commands;
using GothicRoleplay.Items;
using GothicRoleplay.WorldData;

namespace GothicRoleplay;

/// <summary>Item commands.</summary>
public sealed partial class Gamemode
{
    [Command("items", Permission = Accounts.AdminList.Permission, Description = "items with effects; /items map [Gothic folder] reads the effects of the original items from the game files")]
    private string Items(Player caller, string action = "list", [Rest] string? value = null)
    {
        if (action.Equals("map", StringComparison.OrdinalIgnoreCase))
        {
            return MapItems(value);
        }

        ItemBook book = director.Content.Items;
        return Tr($"{book.Items.Count} items with effects and {book.Bonuses.Count} bonuses (behaviors/{ItemBook.FileName}, {ItemBook.GameFileName}). ")
            + Tr("Test: /item ITPO_SPEED");
    }

    [Command("item", Permission = Accounts.AdminList.Permission, Description = "gives an item for tests: /item <instance> [amount]")]
    private string GiveTestItem(Player caller, string item, int amount = 1)
    {
        string instance = item.ToUpperInvariant();
        if (ItemInfoOf(instance) is null && director.Content.Items.Find(instance) is null)
        {
            return Tr($"I do not know the item {instance}.");
        }

        int given = Math.Clamp(amount, 1, 1000);
        using var _ = causes.Begin("command", "/item");
        GiveItem(caller, instance, given);
        return $"{TitleOf(instance)} × {given}";
    }

    private string MapItems(string? directory)
    {
        if (FindGothic(directory) is not { } gothic)
        {
            return Tr("I do not know the Gothic folder. Give it: /items map C:\\Games\\Gothic II");
        }

        try
        {
            ItemBook book = GothicItemReader.Read(gothic);
            foreach (string target in GothicRoleplay.Editor.EditorService.ContentDirectoriesOf(contentDirectory))
            {
                book.Save(target);
            }

            return Tr($"Read {book.Items.Count} items from the game files.");
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            return Tr($"The items were not read: {error.Message}");
        }
    }
}
