namespace GothicRoleplay.Items;

/// <summary>A visual effect on the character (a VisualFX instance from the game), seen by everybody.</summary>
public sealed record VisualEffect : ItemEffect
{
    public string Effect { get; init; } = "";
    public double Seconds { get; init; } = 3;

    public override void Apply(IItemUser user, string item, ItemBook book) => user.ShowVisual(Effect, Seconds);

    internal override void Check(string where, ItemBook book)
    {
        base.Check(where, book);
        Require(Effect.Length > 0 && Seconds is > 0 and <= 600, where, Tr("the effect 'visual' needs 'effect' and 'seconds' up to 600."));
    }
}
