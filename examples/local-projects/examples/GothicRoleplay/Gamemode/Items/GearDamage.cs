using GothicOnline.Api;
using GothicRoleplay.Items.Gear;

namespace GothicRoleplay;

/// <summary>
/// Damage and protection from items.json. The game counts a hit with its own numbers and the server corrects the result.
/// </summary>
public sealed partial class Gamemode
{
    private const int SpellSlots = 7;

    private int CorrectDamage(CharacterDamagedEvent hit)
    {
        GearBook book = director.Content.Gear;
        if (book.IsEmpty || hit.Attacker is not { } attacker || hit.Amount <= 0)
        {
            return hit.Amount;
        }

        ChangedGear? weapon = WeaponOf(book, attacker, hit.Description);
        string[] worn = [.. WornBy(hit.Victim)];
        IReadOnlyList<DamageKind> kinds = DamageKinds.In(hit.Description.Flags.Value);
        if (weapon is null && kinds.All(kind => book.ExtraProtection(worn, kind) == 0))
        {
            return hit.Amount;
        }

        bool isSpell = hit.Description.SpellId is > 0;
        bool isShot = kinds.Contains(DamageKind.Point);
        return new Blow
        {
            Reported = hit.Amount,
            Kinds = kinds,
            NewKind = weapon?.Ours.DamageType != weapon?.Game.DamageType ? weapon?.Ours.DamageType : null,
            Attribute = isSpell ? 0 : isShot ? attacker.Dexterity : attacker.Strength,
            GameDamage = weapon?.Game.Damage ?? 0,
            OurDamage = weapon?.Ours.Damage ?? 0,
            GameProtection = kind => ProtectionOf(hit.Victim, kind),
            OurProtection = kind => ProtectionOf(hit.Victim, kind) + book.ExtraProtection(worn, kind),
            CanGlance = !isSpell && !isShot && attacker.Instance == NpcInstance.Hero,
        }.Corrected();
    }

    private static ChangedGear? WeaponOf(GearBook book, Character attacker, DamageInfo hit)
    {
        Equipment gear = attacker.Equipment;
        if (hit.SpellId is > 0 and int spell)
        {
            return book.OfSpell(spell, Enumerable.Range(0, SpellSlots).Select(slot => gear.GetSpell(slot)?.Value).OfType<string>());
        }

        if (hit.Weapon is { } weapon)
        {
            return book.Find(weapon.Value);
        }

        return attacker.WeaponMode switch
        {
            WeaponMode.Bow or WeaponMode.Crossbow => book.Find(gear.RangedWeapon?.Value),
            WeaponMode.OneHandedSword or WeaponMode.TwoHandedSword or WeaponMode.Dagger => book.Find(gear.MeleeWeapon?.Value),
            _ => null,
        };
    }

    private static IEnumerable<string> WornBy(Character character)
    {
        Equipment gear = character.Equipment;
        ItemInstance?[] worn = [gear.Armor, gear.Helmet, gear.Shield, gear.Amulet, gear.Belt, gear.GetRing(Hand.Left), gear.GetRing(Hand.Right)];
        return worn.OfType<ItemInstance>().Select(item => item.Value);
    }

    private static int ProtectionOf(Character character, DamageKind kind) => character.GetProtection(kind switch
    {
        DamageKind.Blunt => GothicOnline.Api.DamageType.Blunt,
        DamageKind.Edge => GothicOnline.Api.DamageType.Edge,
        DamageKind.Fire => GothicOnline.Api.DamageType.Fire,
        DamageKind.Point => GothicOnline.Api.DamageType.Point,
        _ => GothicOnline.Api.DamageType.Magic,
    });
}
