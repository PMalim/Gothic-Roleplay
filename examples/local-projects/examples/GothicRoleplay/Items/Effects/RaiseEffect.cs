namespace GothicRoleplay.Items;

/// <summary>A lasting raise of an attribute, saved in the database.</summary>
public sealed record RaiseEffect : ItemEffect
{
    public PlayerAttribute Attribute { get; init; }
    public int Amount { get; init; }

    public override void Apply(IItemUser user, string item, ItemBook book) => user.Raise(Attribute, Amount);

    public override IEnumerable<EffectLine> Describe(ItemBook book) =>
        [new EffectLine(Tr($"{PlayerAttributes.NameOf(Attribute)} for good"), ItemText.Signed(Amount))];

    internal override void Check(string where, ItemBook book)
    {
        base.Check(where, book);
        Require(Amount != 0, where, Tr("the effect 'raise' has no 'amount'."));
    }
}
