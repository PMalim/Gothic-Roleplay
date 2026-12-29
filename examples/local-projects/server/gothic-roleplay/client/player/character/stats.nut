// Values shown in the character window.
function characterItemDamage(item) {
    if (item == null) {
        return tr("none");
    }

    local gear = itemGearFind(item.instance);
    local damage = gear != null ? gear.damage : 0;
    for (local type = 0; gear == null && type < 8; type++) {
        damage += item.getDamage(type);
    }

    return damage.tostring();
}

function characterProtection(armor) {
    if (armor == null) {
        return tr("none");
    }

    local gear = itemGearFind(armor.instance);
    return (gear != null ? gear.protection : armor.getProtection(PlayerEdgeDamage)).tostring();
}

function characterPlayTime(minutes) {
    return minutes < 60 ? minutes + " min" : (minutes / 60) + " h " + (minutes % 60) + " min";
}

function characterVitals() {
    local hero = playersHero();
    return [
        {
            name = tr("Health"),
            color = UiTheme.barHealth,
            value = hero.health(),
            max = hero.maxHealth(),
        },
        {
            name = tr("Mana"),
            color = UiTheme.barMana,
            value = hero.mana(),
            max = hero.maxMana(),
        },
        {
            name = tr("Stamina"),
            color = UiTheme.barStamina,
            value = PlayerStamina.value,
            max = PlayerStamina.max,
        },
    ];
}

function characterAttributes() {
    local hero = playersHero();
    return [
        { name = tr("Strength"), value = hero.strength().tostring() },
        { name = tr("Dexterity"), value = hero.dexterity().tostring() },
        { name = tr("Circle of magic"), value = getPlayerMagicLevel(heroId).tostring() },
    ];
}

function characterFight() {
    return [
        { name = tr("Damage in hand"), value = characterItemDamage(getPlayerMeleeWeapon(heroId)) },
        { name = tr("Damage from afar"), value = characterItemDamage(getPlayerRangedWeapon(heroId)) },
        { name = tr("Armor"), value = characterProtection(playersHero().armor()) },
    ];
}

function characterWeaponSkills() {
    return [
        { name = tr("One-handed weapon"), value = getPlayerSkillWeapon(heroId, WEAPON_1H) + "%" },
        { name = tr("Two-handed weapon"), value = getPlayerSkillWeapon(heroId, WEAPON_2H) + "%" },
        { name = tr("Bow"), value = getPlayerSkillWeapon(heroId, WEAPON_BOW) + "%" },
        { name = tr("Crossbow"), value = getPlayerSkillWeapon(heroId, WEAPON_CBOW) + "%" },
    ];
}

function characterOrigin() {
    local lines = [{ name = tr("Belongs to"), value = CharacterCard.guild != "" ? CharacterCard.guild : tr("nobody") }];
    if (CharacterCard.home != "") {
        lines.append({ name = tr("Comes from"), value = CharacterCard.home });
    }

    if (CharacterCard.calling != "") {
        lines.append({ name = tr("Used to be"), value = CharacterCard.calling });
    }

    lines.append({ name = tr("Time in the world"), value = characterPlayTime(CharacterCard.playMinutes) });
    return lines;
}
