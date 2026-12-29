using GothicRoleplay.Items;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Attributes of a player: the base, permanent raises and bonuses written to the character in G2O.</summary>
public sealed partial class Gamemode
{
    private IReadOnlyDictionary<PlayerAttribute, int> RaisedOf(Player player) =>
        TryCharacter(player, out PlayerCharacter? character) ? character.Raised : NothingRaised;

    private void ApplyAttributes(Player player)
    {
        if (!sheets.TryGetValue(player.Id, out PlayerSheet? sheet))
        {
            return;
        }

        IReadOnlyDictionary<PlayerAttribute, int> raised = RaisedOf(player);
        foreach (PlayerAttribute attribute in PlayerAttributes.All)
        {
            WriteAttribute(player, attribute, sheet.ValueOf(attribute, raised));
        }

        if (!player.IsDead && player.Health > player.MaxHealth)
        {
            player.Health = player.MaxHealth;
        }

        if (player.Mana > player.MaxMana)
        {
            player.Mana = player.MaxMana;
        }
    }

    private static int ReadAttribute(Player player, PlayerAttribute attribute) => attribute switch
    {
        PlayerAttribute.MaxHealth => player.MaxHealth,
        PlayerAttribute.MaxMana => player.MaxMana,
        PlayerAttribute.Strength => player.Strength,
        PlayerAttribute.Dexterity => player.Dexterity,
        PlayerAttribute.MagicLevel => player.MagicLevel,
        _ => player.GetWeaponSkill(SkillOf(attribute)).Percent,
    };

    private static void WriteAttribute(Player player, PlayerAttribute attribute, int value)
    {
        if (ReadAttribute(player, attribute) == value)
        {
            return;
        }

        switch (attribute)
        {
            case PlayerAttribute.MaxHealth:
                player.MaxHealth = value;
                break;

            case PlayerAttribute.MaxMana:
                player.MaxMana = value;
                break;

            case PlayerAttribute.Strength:
                player.Strength = value;
                break;

            case PlayerAttribute.Dexterity:
                player.Dexterity = value;
                break;

            case PlayerAttribute.MagicLevel:
                player.MagicLevel = value;
                break;

            default:
                player.SetWeaponSkill(SkillOf(attribute), new Proficiency(value));
                break;
        }
    }

    private static WeaponSkill SkillOf(PlayerAttribute attribute) => attribute switch
    {
        PlayerAttribute.OneHanded => WeaponSkill.OneHanded,
        PlayerAttribute.TwoHanded => WeaponSkill.TwoHanded,
        PlayerAttribute.Bow => WeaponSkill.Bow,
        _ => WeaponSkill.Crossbow,
    };

    private static void ChangeHealth(Player player, int amount)
    {
        int health = player.Health;
        int changed = Math.Clamp(health + amount, 1, player.MaxHealth);
        if (amount != 0 && !player.IsDead && changed != health)
        {
            player.Health = changed;
        }
    }

    private static void ChangeMana(Player player, int amount)
    {
        int mana = player.Mana;
        int changed = Math.Clamp(mana + amount, 0, player.MaxMana);
        if (amount != 0 && changed != mana)
        {
            player.Mana = changed;
        }
    }
}
