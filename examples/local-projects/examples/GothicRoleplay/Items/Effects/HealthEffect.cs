namespace GothicRoleplay.Items;

/// <summary>Health at once: a number, a percent of the maximum or both. A negative one hurts.</summary>
public sealed record HealthEffect : ItemEffect
{
    public int Amount { get; init; }
    public double Percent { get; init; }

    public override void Apply(IItemUser user, string item, ItemBook book) => user.ChangeHealth(Total(Amount, Percent, user.MaxHealth));

    public override IEnumerable<EffectLine> Describe(ItemBook book) => Lines(Tr("Health"), Amount, Percent);

    internal override void Check(string where, ItemBook book)
    {
        base.Check(where, book);
        Require(Amount != 0 || Percent != 0, where, Tr("the effect 'health' has no 'amount' and no 'percent'."));
    }
}
