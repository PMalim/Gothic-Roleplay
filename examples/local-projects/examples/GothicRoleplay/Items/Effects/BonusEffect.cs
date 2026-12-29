namespace GothicRoleplay.Items;

/// <summary>Czasowy bonus z sekcji "bonuses".</summary>
public sealed record BonusEffect : ItemEffect
{
    public string Bonus { get; init; } = "";
    /// <summary>Another time than in the definition of the bonus.</summary>
    public double? Seconds { get; init; }

    public override void Apply(IItemUser user, string item, ItemBook book)
    {
        BonusDefinition bonus = book.Bonuses[Bonus];
        user.AddBonus(Bonus, bonus, item, Seconds ?? bonus.Seconds);
    }

    public override IEnumerable<EffectLine> Describe(ItemBook book)
    {
        BonusDefinition bonus = book.Bonuses[Bonus];
        yield return new EffectLine(bonus.Name, ItemText.Time(Seconds ?? bonus.Seconds));

        string details = bonus.Details();
        if (details.Length > 0)
        {
            yield return new EffectLine(details);
        }
    }

    internal override void Check(string where, ItemBook book)
    {
        base.Check(where, book);
        Require(book.Bonuses.ContainsKey(Bonus), where, Tr($"there is no bonus '{Bonus}' in the section 'bonuses'."));
        Require(Seconds is null or (> 0 and <= BonusDefinition.LongestSeconds), where, Tr("the time of a bonus must be from 0 to 86400 s."));
    }
}
