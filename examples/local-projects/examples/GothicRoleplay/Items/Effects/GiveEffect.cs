namespace GothicRoleplay.Items;

/// <summary>Gives another item, e.g. gold from a purse.</summary>
public sealed record GiveEffect : ItemEffect
{
    public string Item { get; init; } = "";
    public int Amount { get; init; } = 1;

    public override void Apply(IItemUser user, string item, ItemBook book) => user.Give(Item, Amount);

    internal override void Check(string where, ItemBook book)
    {
        base.Check(where, book);
        Require(Item.Length > 0 && Amount is > 0 and <= 10_000, where, Tr("the effect 'give' needs 'item' and 'amount' from 1 to 10000."));
    }
}
