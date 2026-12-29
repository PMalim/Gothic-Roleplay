namespace GothicRoleplay.Editor;

/// <summary>The hero of an editing player flies with the camera, which the game takes for a fall.</summary>
public sealed partial class EditorService
{
    private static readonly TimeSpan SafeAfterLanding = TimeSpan.FromSeconds(5);
    private readonly Dictionary<PlayerId, TimeSpan> landedAt = [];

    private void StartFalls() => subscriptions.Add(server.Events.CharacterDamaged.Subscribe(e =>
    {
        // Without an attacker: a fall.
        if (e.Attacker is null && e.Victim is Player player && IsFlying(player.Id))
        {
            e.Cancel();
        }
    }));

    private bool IsFlying(PlayerId player) =>
        director.Editing.Contains(player)
        || (landedAt.TryGetValue(player, out TimeSpan landed) && server.Clock.Elapsed - landed < SafeAfterLanding);
}
