using GothicOnline.Api;
using GothicRoleplay.Accounts;
using GothicRoleplay.Items;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Logging out: from the world back to the lobby, without leaving the server.</summary>
public sealed partial class Gamemode
{
    private void LogOut(Player player, string token)
    {
        if (lobby.TryGetValue(player.Id, out LobbySession? session))
        {
            if (!session.IsBusy)
            {
                ForgetToken(token);
                StopPrologue(player, session);
                lobby[player.Id] = new LobbySession(session.OldKey);
                logins.Remove(player.Id);
                ShowLogin(player);
            }

            return;
        }

        if (store is null)
        {
            Notify(player, Tr("This server works without accounts, so there is nothing to log out of."));
            return;
        }

        if (!player.IsSpawned || player.IsDead || (TryCharacter(player, out PlayerCharacter? character) && character.IsUnconscious))
        {
            Notify(player, Tr("You cannot log out while you are unconscious."));
            return;
        }

        ForgetToken(token);
        LeaveWorld(player);
        EnterLobby(player, "");
    }

    /// <summary>Saves the character and takes everything of theirs off the player, as the next one may be somebody else.</summary>
    private void LeaveWorld(Player player)
    {
        if (rides.TryGetValue(player.Id, out Ride? ride))
        {
            Release(ride, false);
        }

        EndDialogue(player);
        LeaveShrine(player);
        LeavePlayer(player);
        if (player.Instance != NpcInstance.Hero)
        {
            TakeInstance(player, NpcInstance.Hero);
        }

        player.RemoveWeapon();
        if (sheets.TryGetValue(player.Id, out PlayerSheet? sheet))
        {
            // The character is gone already, so the attributes return to the base, without its permanent raises.
            InterruptUse(player, sheet);
            sheet.Bonuses.Lasting = [];
            sheet.Bonuses.Clear();
            BonusesChanged(player, sheet);
            sheets.Remove(player.Id);
        }

        if (ledgers.Remove(player.Id, out ItemLedger? ledger))
        {
            foreach (string item in ledger.Items.ToArray())
            {
                player.Inventory.Remove(new ItemInstance(item), ledger.AmountOf(item));
            }
        }

        untracked.Remove(player.Id);
        ownLooks.Remove(player.Id);
        identityKeys.Remove(player.Id);
        shownStamina.Remove(player.Id);
        visits.Remove(player.Id);
        ForgetLife(player.Id);
        director.Forget(player);
        Place(player);
    }
}
