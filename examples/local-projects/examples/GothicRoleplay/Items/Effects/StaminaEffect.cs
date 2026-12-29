namespace GothicRoleplay.Items;

/// <summary>Stamina at once: a number, a percent of the maximum or both. A negative one tires.</summary>
public sealed record StaminaEffect : ItemEffect
{
    public int Amount { get; init; }
    public double Percent { get; init; }

    public override void Apply(IItemUser user, string item, ItemBook book) => user.ChangeStamina(Total(Amount, Percent, user.MaxStamina));

    public override IEnumerable<EffectLine> Describe(ItemBook book) => Lines(Tr("Stamina"), Amount, Percent);

    internal override void Check(string where, ItemBook book)
    {
        base.Check(where, book);
        Require(Amount != 0 || Percent != 0, where, Tr("the effect 'stamina' has no 'amount' and no 'percent'."));
    }
}
