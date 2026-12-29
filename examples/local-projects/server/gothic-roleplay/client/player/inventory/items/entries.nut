// Items of the hero prepared for the window.
PlayerGoldInstance <- "ITMI_GOLD";

function playerItemEquipped(item) {
    return playerItemHas(item.flags, ITEM_FLAG_ACTIVE);
}

function playerItemAction(item, group) {
    local ammunition = playerItemHas(item.mainflag, ITEM_CAT_MUN);
    local equipable = group == "wear"
        || (group == "weapon" && !ammunition)
        || playerItemHas(item.mainflag, ITEM_CAT_RUNE);

    if (equipable) {
        return playerItemEquipped(item) ? "unequip" : "equip";
    }

    local usable = group == "food"
        || group == "potion"
        || group == "document"
        || playerItemHas(item.flags, ITEM_FLAG_TORCH)
        || item.scemeName != ""
        || itemCatalogUsable(item.instance);

    return usable ? "use" : "";
}

function playerItemKey(item) {
    return item.instance + (playerItemEquipped(item) ? "|equipped" : "|carried");
}

function playerItemTitle(item) {
    local known = itemCatalogFind(item.instance);
    if (known != null && known.title != "") {
        return known.title;
    }

    return item.description != "" ? item.description : item.name;
}

function playerItemEntry(item) {
    local group = playerItemGroup(item);

    return {
        key = playerItemKey(item),
        instance = item.instance,
        title = playerItemTitle(item),
        group = group,
        order = playerItemGroupOrder(group),
        action = playerItemAction(item, group),
        equipped = playerItemEquipped(item),
        amount = item.amount,
    };
}

function playerItemCompare(first, second) {
    if (first.equipped != second.equipped) {
        return first.equipped ? -1 : 1;
    }

    return first.order <=> second.order
        || first.title <=> second.title
        || first.key <=> second.key;
}

function playerItemEntries() {
    local byKey = {};

    foreach (item in getEq()) {
        if (item == null || item.amount <= 0) {
            continue;
        }

        local key = playerItemKey(item);
        if (key in byKey) {
            byKey[key].amount += item.amount;
        } else {
            byKey[key] <- playerItemEntry(item);
        }
    }

    local entries = byKey.values();
    entries.sort(playerItemCompare);
    return entries;
}

function playerItemFind(key) {
    foreach (item in getEq()) {
        if (item != null && item.amount > 0 && playerItemKey(item) == key) {
            return item;
        }
    }

    return null;
}
