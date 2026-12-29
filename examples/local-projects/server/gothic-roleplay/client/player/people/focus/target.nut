// What to write above the thing the hero looks at.
FocusNameColor <- [236, 224, 196, 255];
FocusThingColor <- [204, 196, 176, 255];

function focusHint(person) {
    if (person.dead()) {
        return tr("Unconscious  [Ctrl] Heal");
    }

    local relation = person.relation();
    return playerRelationIsStranger(relation.id) ? "" : relation.title;
}

function focusPlainName(id, name) {
    local ending = " (" + id + ")";
    local at = name.len() - ending.len();
    return at > 0 && name.slice(at) == ending ? name.slice(0, at) : name;
}

function focusNear(id) {
    local hero = getPlayerPosition(heroId);
    local other = getPlayerPosition(id);
    if (hero == null || other == null) {
        return 1.0;
    }

    local distance = getDistance3d(hero.x, hero.y, hero.z, other.x, other.y, other.z);
    return uiClamp(1.15 - distance / 4000.0, 0.75, 1.0);
}

function focusHealth(id) {
    if (getPlayerWeaponMode(heroId) == WEAPONMODE_NONE || isPlayerDead(id)) {
        return -1.0;
    }

    local most = getPlayerMaxHealth(id);
    return most > 0 ? uiClamp(getPlayerHealth(id) / most.tofloat(), 0.0, 1.0) : -1.0;
}

function focusTarget(id, name) {
    if (id == null || id < 0) {
        return { id = -1, name = name, hint = "", color = FocusThingColor, health = -1.0, near = 1.0 };
    }

    local target = {
        id = id,
        name = focusPlainName(id, name),
        hint = "",
        color = FocusNameColor,
        health = focusHealth(id),
        near = focusNear(id),
    };

    local person = playersIs(id) && id != heroId ? playersGet(id) : null;
    if (person != null && (person.identified() || person.dead())) {
        local relation = person.relation();
        target.hint = focusHint(person);

        if (!playerRelationIsStranger(relation.id)) {
            target.color = [relation.color[0], relation.color[1], relation.color[2], 255];
        }
    }

    return target;
}
