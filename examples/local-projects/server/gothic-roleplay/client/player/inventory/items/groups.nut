// Kinds of items and their order.
PlayerItemGroups <- [
    { id = "all", title = tr("Everything"), icon = UiTheme.texAll },
    { id = "weapon", title = tr("Weapons"), icon = UiTheme.texSword },
    { id = "wear", title = tr("Clothing"), icon = UiTheme.texHelmet },
    { id = "magic", title = tr("Magic"), icon = UiTheme.texMeteor },
    { id = "food", title = tr("Food"), icon = UiTheme.texApple },
    { id = "potion", title = tr("Potions"), icon = UiTheme.texFlask },
    { id = "document", title = tr("Writings"), icon = UiTheme.texScroll },
    { id = "other", title = tr("Other"), icon = UiTheme.texBag },
];

function playerItemHas(value, bits) {
    return (value & bits) != 0;
}

function playerItemGroup(item) {
    local jewellery = ITEM_FLAG_RING | ITEM_FLAG_AMULET | ITEM_FLAG_BELT;

    if (playerItemHas(item.mainflag, ITEM_CAT_ARMOR) || playerItemHas(item.flags, jewellery)) {
        return "wear";
    }

    if (playerItemHas(item.mainflag, ITEM_CAT_NF | ITEM_CAT_FF | ITEM_CAT_MUN)) {
        return "weapon";
    }

    if (playerItemHas(item.mainflag, ITEM_CAT_RUNE | ITEM_CAT_MAGIC)) {
        return "magic";
    }

    if (playerItemHas(item.mainflag, ITEM_CAT_POTION)) {
        return "potion";
    }

    if (playerItemHas(item.mainflag, ITEM_CAT_FOOD)) {
        return "food";
    }

    return playerItemHas(item.mainflag, ITEM_CAT_DOCS) ? "document" : "other";
}

function playerItemGroupOrder(id) {
    foreach (i, group in PlayerItemGroups) {
        if (group.id == id) {
            return i;
        }
    }

    return PlayerItemGroups.len();
}
