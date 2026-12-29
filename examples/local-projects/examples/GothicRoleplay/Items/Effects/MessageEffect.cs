namespace GothicRoleplay.Items;

/// <summary>A caption for the player only.</summary>
public sealed record MessageEffect : ItemEffect
{
    public string Text { get; init; } = "";

    public override void Apply(IItemUser user, string item, ItemBook book) => user.Notice(Text);
}
