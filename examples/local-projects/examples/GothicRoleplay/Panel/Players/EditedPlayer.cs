using GothicRoleplay.Players;
using GothicRoleplay.Players.Diary;

namespace GothicRoleplay.Panel.Players;

/// <summary>A character an administrator looks at or changes: one in the world, or one just read from the database.</summary>
internal sealed class EditedPlayer(PlayerCharacter character, ItemLedger items, string guild)
{
    public PlayerCharacter Character { get; } = character;
    public ItemLedger Items { get; } = items;
    /// <summary>False: the first things come with the first entry, so nothing can be added yet.</summary>
    public bool HasItems { get; init; } = true;
    public string Guild { get; private set; } = guild;

    public void Join(string guild)
    {
        if (Guild != guild)
        {
            Guild = guild;
            Character.Diary.Note(DiaryKinds.Guild, guild, 1, 1);
        }
    }

    /// <summary>A character that is not in the world.</summary>
    public static EditedPlayer From(PlayerRecord record, DiaryCauses causes)
    {
        var character = new PlayerCharacter(record.Key, record.Nickname) { Diary = new PlayerDiary(causes) };
        character.Restore(record);
        character.Gear = record.Inventory?.Gear ?? character.Gear;
        character.OpenDiary();
        var items = new ItemLedger();
        foreach ((string item, int amount) in record.Inventory?.Items ?? new Dictionary<string, int>())
        {
            items.Add(item, amount);
        }

        items.Changed += (item, change, left) => character.Diary.Note(DiaryKinds.Item, item.ToUpperInvariant(), change, left);
        return new EditedPlayer(character, items, record.Guild) { HasItems = record.Inventory is not null };
    }

    /// <summary>The changed record. Gear that is no longer in the inventory comes off.</summary>
    public PlayerRecord Save(PlayerRecord record)
    {
        PlayerRecord changed = Character.Fill(record);
        if (record.Inventory is { } inventory)
        {
            changed = changed with
            {
                Inventory = new PlayerInventory(
                    Items.Items.ToDictionary(item => item, Items.AmountOf),
                    inventory.Gear.Where(gear => Items.AmountOf(gear.Value) > 0).ToDictionary()),
            };
        }

        return changed with { Guild = Guild, Diary = Character.Diary.Take(), IsAway = true };
    }
}
