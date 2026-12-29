namespace GothicRoleplay.Items;

/// <summary>A sound of the game (a WAV file or an SFX instance), heard next to the character.</summary>
public sealed record SoundEffect : ItemEffect
{
    public string Sound { get; init; } = "";

    public override void Apply(IItemUser user, string item, ItemBook book) => user.PlaySound(Sound);
}
