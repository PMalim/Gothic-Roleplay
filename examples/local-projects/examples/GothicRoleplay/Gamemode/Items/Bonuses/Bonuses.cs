using GothicRoleplay.Items;

namespace GothicRoleplay;

/// <summary>Temporary bonuses and permanent raises of a player's attributes, and how clients see them.</summary>
public sealed partial class Gamemode
{
    private static readonly IReadOnlyDictionary<PlayerAttribute, int> NothingRaised = new Dictionary<PlayerAttribute, int>();

    private void StartBonuses()
    {
        server.Network.Register<BonusesMessage>();
        server.Network.Register<VisualMessage>();
        server.Network.Register<SoundMessage>();

        // After the handler that cancels hits between friendly NPCs.
        server.Events.CharacterDamaged.Subscribe(e =>
        {
            int damage = CorrectDamage(e);
            if (e.Attacker is Player attacker && sheets.TryGetValue(attacker.Id, out PlayerSheet? strong))
            {
                damage = strong.Bonuses.Dealt(damage);
            }

            if (e.Victim is Player victim && sheets.TryGetValue(victim.Id, out PlayerSheet? hurt))
            {
                damage = hurt.Bonuses.Taken(damage);
                InterruptUse(victim, hurt);
            }

            if (damage != e.Amount)
            {
                e.Amount = damage;
            }
        });

        server.Events.CharacterDied.Subscribe(e =>
        {
            if (e.Victim is Player player && sheets.TryGetValue(player.Id, out PlayerSheet? sheet))
            {
                InterruptUse(player, sheet);
                if (sheet.Bonuses.Clear())
                {
                    BonusesChanged(player, sheet);
                }
            }
        });
    }

    private void UpdateBonuses(Player player, PlayerSheet sheet, TimeSpan now, TimeSpan delta)
    {
        if ((sheet.Bonuses.Active.Count == 0 && sheet.Bonuses.Lasting.Count == 0) || !player.IsSpawned || player.IsDead)
        {
            return;
        }

        (int health, int mana) = sheet.Bonuses.Regenerate(delta);
        ChangeHealth(player, health);
        ChangeMana(player, mana);

        if (sheet.Bonuses.Expire(now))
        {
            BonusesChanged(player, sheet);
        }
    }

    private void BonusesChanged(Player player, PlayerSheet sheet)
    {
        ApplyAttributes(player);
        // A beast from /instance cannot wear human overlays; they come back with the hero.
        if (player.Instance == NpcInstance.Hero)
        {
            ApplyOverlays(player, sheet);
        }

        ApplyVisuals(player, sheet);
        SendBonuses(player, sheet);
    }
}
