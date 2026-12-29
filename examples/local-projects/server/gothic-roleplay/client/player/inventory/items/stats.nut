// Lines about an item: damage, protection, requirements and effects.
PlayerRequirements <- [
    { attribute = 4, name = tr("Required strength"), file = UiTheme.texArm },
    { attribute = 5, name = tr("Required dexterity"), file = UiTheme.texTarget },
    { attribute = 3, name = tr("Required mana"), file = UiTheme.texDrop },
    { attribute = 2, name = tr("Required mana"), file = UiTheme.texDrop },
];

PlayerEdgeDamage <- 2;

function playerItemGearStats(gear) {
    local stats = [];

    if (gear.damage > 0) {
        stats.append({ name = tr("Damage"), value = gear.damage, file = UiTheme.texSword });
    }

    if (gear.protection > 0) {
        stats.append({
            name = tr("Protection from weapons"),
            value = gear.protection,
            file = UiTheme.texShield,
        });
    }

    return stats;
}

function playerItemStats(item) {
    local gear = itemGearFind(item.instance);
    if (gear != null) {
        return playerItemGearStats(gear);
    }

    local stats = [];
    local damage = 0;

    for (local type = 0; type < 8; type++) {
        damage += item.getDamage(type);
    }

    if (damage > 0) {
        stats.append({ name = tr("Damage"), value = damage, file = UiTheme.texSword });
    }

    local protection = item.getProtection(PlayerEdgeDamage);
    if (protection > 0) {
        stats.append({
            name = tr("Protection from weapons"),
            value = protection,
            file = UiTheme.texShield,
        });
    }

    for (local i = 0; i < 3; i++) {
        foreach (requirement in PlayerRequirements) {
            local value = item.getCondValue(i);

            if (value > 0 && item.getCondAtr(i) == requirement.attribute) {
                stats.append({ name = requirement.name, value = value, file = requirement.file });
            }
        }
    }

    return stats;
}

function playerItemCatalogLines(item, entry) {
    local lines = clone entry.lines;

    for (local i = 0; i < 6; i++) {
        if (item.getText(i) != "" && item.value > 0 && item.getCount(i) == item.value) {
            local value = entry.value >= 0 ? entry.value : item.value;
            lines.append({ text = item.getText(i), count = value.tostring() });
            break;
        }
    }

    return lines;
}

function playerItemLines(item) {
    local entry = itemCatalogFind(item.instance);
    if (entry != null && entry.lines.len() > 0) {
        return playerItemCatalogLines(item, entry);
    }

    local lines = [];
    local shown = playerItemStats(item).map(@(stat) stat.value);

    for (local i = 0; i < 6; i++) {
        local text = item.getText(i);
        local count = item.getCount(i);
        local repeated = i < 5 && count != 0 ? shown.find(count) : null;

        if (repeated != null) {
            shown.remove(repeated);
            continue;
        }

        if (text != "") {
            lines.append({ text = text, count = count != 0 ? count.tostring() : "" });
        }
    }

    return lines;
}
