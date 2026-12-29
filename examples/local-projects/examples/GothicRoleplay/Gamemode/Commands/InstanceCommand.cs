using GothicOnline.Api;
using GothicOnline.Commands;
using GothicRoleplay.Items;
using GothicRoleplay.WorldData;

namespace GothicRoleplay;

/// <summary>
/// The command /instance: the player gets the body of another instance from the game and keeps their attributes, health and
/// bonuses.
/// </summary>
public sealed partial class Gamemode
{
    private const int InstanceHints = 12;

    private readonly Dictionary<PlayerId, PlayerVisual> ownLooks = [];
    private InstanceCatalog? instances;

    private void StartInstances()
    {
        server.Events.PlayerDisconnected.Subscribe(e => ownLooks.Remove(e.Player.Id));
        if (!File.Exists(ServerDataFile))
        {
            server.Log($"{ServerDataFile} is missing: people will be made from their instances, together with the dialogues of the game.");
            return;
        }

        instances = InstanceCatalog.Load(ServerDataFile);
        director.HumanLook = instance => instances.HumanLook(instance.Value);
    }

    [Command("instance", Permission = Accounts.AdminList.Permission, Description = "changes the player's instance: /instance <name> [nick | id], e.g. /instance WOLF; /instance reset returns to the character")]
    private string ChangeInstance(Player caller, string? name = null, string? who = null)
    {
        Player? target = who is null ? caller : FindPlayer(who);
        if (target is null)
        {
            return Tr($"There is no player '{who}'.");
        }

        if (name is null)
        {
            return Tr($"{target.Name}: {target.Instance.Value}. Usage: /instance <name> [nick | id], e.g. /instance WOLF. Back: /instance reset.");
        }

        if (!target.IsSpawned || target.IsDead)
        {
            return Tr($"{target.Name} is dead or has not entered the game yet.");
        }

        if (name.ToLowerInvariant() is "reset" or "pc_hero")
        {
            TakeInstance(target, NpcInstance.Hero);
            return Tr($"{target.Name} is back in the own character.");
        }

        instances ??= InstanceCatalog.Load(ServerDataFile);
        if (instances.Find(name) is not { } found)
        {
            IReadOnlyList<string> similar = instances.Search(name, InstanceHints);
            return similar.Count > 0
                ? Tr($"There is no instance '{name}'. Similar: {string.Join(", ", similar)}")
                : Tr($"There is no instance '{name}' or a similar one (the server knows {instances.Count}).");
        }

        TakeInstance(target, new NpcInstance(found));
        server.Log($"/instance: {caller.Name} changes the player {target.Name} into {found}");
        return Tr($"{target.Name} is now {found}. Back: /instance reset.");
    }

    private Player? FindPlayer(string text) =>
        server.Players.FirstOrDefault(player => player.Name.Equals(text, StringComparison.OrdinalIgnoreCase))
        ?? (int.TryParse(text, out int id) ? server.Players.FirstOrDefault(player => player.Id.Value == id) : null);

    private void TakeInstance(Player player, NpcInstance instance)
    {
        bool isHero = instance == NpcInstance.Hero;
        int health = player.Health;
        int mana = player.Mana;
        sheets.TryGetValue(player.Id, out PlayerSheet? sheet);

        if (sheet is not null)
        {
            InterruptUse(player, sheet);
        }

        if (!isHero && player.Instance == NpcInstance.Hero)
        {
            ownLooks[player.Id] = player.Visual;
        }

        player.RemoveWeapon();
        player.Instance = instance;

        if (isHero && ownLooks.Remove(player.Id, out PlayerVisual? look))
        {
            player.SetVisual(look);
        }

        if (isHero && TryCharacter(player, out var character))
        {
            ShowLook(player, character);
        }

        ShowNewFace(player);

        // The new instance brings its own attributes; the character keeps the ones it has earned.
        ApplyAttributes(player);
        player.Health = Math.Clamp(health, 1, player.MaxHealth);
        player.Mana = Math.Clamp(mana, 0, player.MaxMana);

        if (sheet is not null)
        {
            // Overlays disappear with the old body, and only the human one can wear them.
            sheet.Overlays.Clear();
            if (isHero)
            {
                ApplyOverlays(player, sheet);
            }
        }
    }
}
