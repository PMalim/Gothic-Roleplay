namespace GothicRoleplay.Items;

/// <summary>"mana": gives mana, or takes it when negative.</summary>
public sealed record ManaEffect : ItemEffect
{
    public int Amount { get; init; }
    public double Percent { get; init; }

    public override void Apply(IItemUser user, string item, ItemBook book) => user.ChangeMana(Total(Amount, Percent, user.MaxMana));

    public override IEnumerable<EffectLine> Describe(ItemBook book) => Lines("Mana", Amount, Percent);

    internal override void Check(string where, ItemBook book)
    {
        base.Check(where, book);
        Require(Amount != 0 || Percent != 0, where, Tr("the effect 'mana' has no 'amount' and no 'percent'."));
    }
}
