// Items worn by the hero whose numbers the server has changed. Damage and protection are corrected on the server;
// here we only show them, check the requirements and change the mana cost of a rune.
ItemGear <- {
    known = {},
    gameMana = {},
};

// The order comes from the server's list of attributes.
ItemGearNeeds <- [
    { name = "Maks. zdrowie", condition = 1, read = @() getPlayerMaxHealth(heroId) },
    { name = "Maks. mana", condition = 3, read = @() getPlayerMaxMana(heroId) },
    { name = tr("Strength"), condition = 4, read = @() getPlayerStrength(heroId) },
    { name = tr("Dexterity"), condition = 5, read = @() getPlayerDexterity(heroId) },
    { name = tr("One-handed weapon"), condition = 0, read = @() getPlayerSkillWeapon(heroId, WEAPON_1H) },
    { name = tr("Two-handed weapon"), condition = 0, read = @() getPlayerSkillWeapon(heroId, WEAPON_2H) },
    { name = tr("Bow"), condition = 0, read = @() getPlayerSkillWeapon(heroId, WEAPON_BOW) },
    { name = tr("Crossbow"), condition = 0, read = @() getPlayerSkillWeapon(heroId, WEAPON_CBOW) },
    { name = tr("Circle of magic"), condition = 0, read = @() getPlayerMagicLevel(heroId) },
];

ItemConditionCount <- 3;

function itemGearFind(instance) {
    local key = instance.toupper();
    return key in ItemGear.known ? ItemGear.known[key] : null;
}

function itemGearReadNeeds(text) {
    if (text == "") {
        return [];
    }

    return split(text, ";").map(function(part) {
        local pair = split(part, ":");
        return { attribute = pair[0].tointeger(), value = pair[1].tointeger() };
    });
}

function itemGearObstacle(instance) {
    local gear = itemGearFind(instance);
    if (gear == null) {
        return "";
    }

    foreach (need in gear.needs) {
        local attribute = ItemGearNeeds[need.attribute];
        if (attribute.read() < need.value) {
            return tr("Required: ") + attribute.name + " " + need.value + ".";
        }
    }

    return "";
}

// The game checks its own requirements too, so the item has to carry ours.
function itemGearPrepare(item) {
    local gear = itemGearFind(item.instance);
    if (gear == null) {
        return;
    }

    local conditions = [];
    local circle = 0;

    foreach (need in gear.needs) {
        local condition = ItemGearNeeds[need.attribute].condition;
        if (condition > 0) {
            conditions.append({ attribute = condition, value = need.value });
        } else if (need.attribute == ItemGearNeeds.len() - 1) {
            circle = need.value;
        }
    }

    for (local i = 0; i < ItemConditionCount; i++) {
        local used = i < conditions.len();
        item.setCondAtr(i, used ? conditions[i].attribute : 0);
        item.setCondValue(i, used ? conditions[i].value : 0);
    }

    item.mag_circle = circle;
}

function itemGearRestoreMana() {
    foreach (name, value in ItemGear.gameMana) {
        Daedalus.symbol(name).setValue(value);
    }

    ItemGear.gameMana = {};
}

function itemGearSetMana(name, value) {
    local symbol = name != "" ? Daedalus.symbol(name) : null;
    if (symbol == null) {
        return;
    }

    if (!(name in ItemGear.gameMana)) {
        ItemGear.gameMana[name] <- symbol.getValue();
    }

    symbol.setValue(value);
}

CSharpProtocol.on(GearMessage, function(message) {
    if (message.first) {
        ItemGear.known = {};
        itemGearRestoreMana();
    }

    foreach (i, instance in message.items) {
        ItemGear.known[instance] <- {
            damage = message.damage[i],
            protection = message.protection[i],
            needs = itemGearReadNeeds(message.needs[i]),
        };

        itemGearSetMana(message.manaSymbols[i], message.mana[i]);
    }
});
