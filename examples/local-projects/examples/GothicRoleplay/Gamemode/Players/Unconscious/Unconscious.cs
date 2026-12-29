using GothicOnline.Api;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>
/// A player without health lies unconscious until somebody heals them. For G2O it is an ordinary death that never respawns
/// by itself, so NPCs leave the body alone and every kind of damage ends the same way. Leaving the server does not help.
/// </summary>
public sealed partial class Gamemode
{
    private void StartUnconscious()
    {
        // After StartDiaries: the diary writes down only the first fall, not lying down again after a return to the server.
        server.Events.CharacterDied.Subscribe(e =>
        {
            if (e.Victim is Player player)
            {
                Fall(player);
            }
        });
        StartFirstAid();
        StartNpcHelp();
    }

    private void Fall(Player player)
    {
        if (!TryCharacter(player, out PlayerCharacter? character))
        {
            // Still in the lobby or the prologue: there is nobody around to help.
            server.Post(_ => RiseIfFallen(player));
            return;
        }

        // The equipment can be read only until the respawn.
        RememberGear(player, character);
        character.IsUnconscious = true;
        CloseWindow(player);
    }

    private void RiseIfFallen(Player player)
    {
        if (player.IsValid && player.IsDead)
        {
            Raise(player, player.MaxHealth);
        }
    }

    /// <summary>Whoever left the server unconscious lies down again where they were lying.</summary>
    private void LieDownAgain(Player player, PlayerCharacter character, Position place)
    {
        if (!IsCurrent(player, character) || !character.IsUnconscious || player.IsDead)
        {
            return;
        }

        player.Position = place;
        player.Health = 0;
    }
}
