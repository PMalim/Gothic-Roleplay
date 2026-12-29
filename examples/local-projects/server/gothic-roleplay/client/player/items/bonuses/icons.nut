// Pictures of bonuses; the numbers match BonusIcon on the server.
PlayerBonusIcons <- {
    Spark = UiTheme.texSpark,
    Speed = UiTheme.texBoot,
    Food = UiTheme.texApple,
    Drink = UiTheme.texMug,
    Herb = UiTheme.texLeaf,
    Poison = UiTheme.texSkull,
    Music = UiTheme.texNote,
    Health = UiTheme.texHeart,
    Mana = UiTheme.texDrop,
    Strength = UiTheme.texArm,
    Dexterity = UiTheme.texFeather,
    Weapon = UiTheme.texSword,
    Bow = UiTheme.texBow,
    Magic = UiTheme.texMeteor,
    Shield = UiTheme.texShield,
};

function playerBonusIcon(name) {
    return name in PlayerBonusIcons ? PlayerBonusIcons[name] : UiTheme.texSpark;
}

function playerBonusParts(text) {
    local parts = [];
    foreach (line in split(text, "\n")) {
        local fields = split(line, "|");
        if (fields.len() == 3) {
            parts.append({ icon = playerBonusIcon(fields[0]), value = fields[1], good = fields[2] == "1" });
        }
    }

    return parts;
}
