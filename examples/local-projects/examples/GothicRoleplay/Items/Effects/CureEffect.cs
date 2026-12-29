namespace GothicRoleplay.Items;

/// <summary>Ends one bonus or, without "bonus", all harmful ones.</summary>
public sealed record CureEffect : ItemEffect
{
    public string? Bonus { get; init; }

    public override void Apply(IItemUser user, string item, ItemBook book) => user.EndBonus(Bonus);

    public override IEnumerable<EffectLine> Describe(ItemBook book) =>
        [new EffectLine(Bonus is null ? Tr("Removes bad effects") : Tr($"Removes: {book.Bonuses[Bonus].Name}"))];

    internal override void Check(string where, ItemBook book)
    {
        base.Check(where, book);
        Require(Bonus is null || book.Bonuses.ContainsKey(Bonus), where, Tr($"there is no bonus '{Bonus}' in the section 'bonuses'."));
    }
}
