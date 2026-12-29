using GothicOnline.Api;
using GothicRoleplay.Items;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>
/// Getting up where one was lying. G2O returns a bare, unspawned hero with 40 health, so the body, the attributes, the look
/// and the gear are given again. An unspawned player sees no NPCs and nobody sees the player.
/// </summary>
public sealed partial class Gamemode
{
    /// <summary>What the respawn of G2O would lose.</summary>
    private sealed record Rise(Position Place, Angle Angle, int Health, int Mana);

    private readonly Dictionary<PlayerId, Rise> rises = [];

    private void StartRising()
    {
        server.Events.CharacterRespawned.Subscribe(e =>
        {
            if (e.Character is Player player)
            {
                Revive(player);
            }
        });
        server.Events.PlayerDisconnected.Subscribe(e => rises.Remove(e.Player.Id));
    }

    private void Raise(Player player, int health)
    {
        rises[player.Id] = new Rise(player.Position, player.Angle, health, player.Mana);
        player.Respawn();
    }

    private void Revive(Player player)
    {
        rises.Remove(player.Id, out Rise? rise);
        ownLooks.Remove(player.Id);
        PrepareBody(player);
        ApplyAttributes(player);
        player.Health = Math.Clamp(rise?.Health ?? player.MaxHealth, 1, player.MaxHealth);
        player.Mana = Math.Clamp(rise?.Mana ?? player.MaxMana, 0, player.MaxMana);
        if (rise is not null)
        {
            player.Position = rise.Place;
            player.SetAngle(rise.Angle, false);
        }

        if (sheets.TryGetValue(player.Id, out PlayerSheet? sheet))
        {
            // The overlays disappeared with the old body.
            sheet.Overlays.Clear();
        }

        if (!TryCharacter(player, out PlayerCharacter? character))
        {
            player.Spawn();
            return;
        }

        // Until the client puts the gear on, a save keeps the gear from before the fall.
        character.GearSettlesAt = server.Clock.Elapsed + GearSettles;
        character.IsUnconscious = false;
        ShowLook(player, character);
        player.Spawn();
        ReturnItems(player, character);
        EnterCell(player);
        SavePlayer(player, character);
        server.Log($"{player.Name} is conscious again: health {player.Health}/{player.MaxHealth}, spawned: {player.IsSpawned}.");
    }

    /// <summary>Taking the items first makes the amounts right whether or not the game kept them.</summary>
    private void ReturnItems(Player player, PlayerCharacter character)
    {
        if (!ledgers.TryGetValue(player.Id, out ItemLedger? ledger))
        {
            return;
        }

        Dictionary<string, int> items = ledger.Items.ToDictionary(item => item, ledger.AmountOf);
        foreach ((string item, int amount) in items)
        {
            var instance = new ItemInstance(item);
            player.Inventory.Remove(instance, amount);
            player.Inventory.Give(instance, amount);
        }

        GearSlots.PutOn(player, new PlayerInventory(items, character.Gear));
    }

    /// <summary>A wolf wears nothing, but the clothes still belong to the character inside.</summary>
    private void RememberGear(Player player, PlayerCharacter character)
    {
        if (server.Clock.Elapsed >= character.GearSettlesAt && player.Instance == NpcInstance.Hero)
        {
            character.Gear = GearSlots.Read(player.Equipment);
        }
    }
}
