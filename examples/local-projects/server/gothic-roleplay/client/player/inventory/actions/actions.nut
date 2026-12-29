// Using, equipping and dropping items.
PlayerItemActionNames <- {
    use = tr("Use"),
    equip = tr("Equip"),
    unequip = tr("Unequip"),
    putAway = tr("Drop"),
};

PlayerSwimmingLevel <- 2;

function playerInventoryBodyObstacle() {
    if (isPlayerDead(heroId)) {
        return tr("You are unconscious.");
    }

    if (getPlayerWaterLevel(heroId) == PlayerSwimmingLevel) {
        return tr("You cannot do that while swimming.");
    }

    return "";
}

function playerInventoryObstacle() {
    local obstacle = playerInventoryBodyObstacle();
    if (obstacle != "") {
        return obstacle;
    }

    if (getPlayerWeaponMode(heroId) != WEAPONMODE_NONE) {
        return tr("Put your weapon away first.");
    }

    return "";
}

function playerInventoryAct(entry) {
    if (entry.action == "") {
        return;
    }

    local item = playerItemFind(entry.key);
    if (item == null) {
        return;
    }

    local throughServer = entry.action == "use" && itemCatalogUsable(entry.instance);
    local obstacle = throughServer ? playerInventoryBodyObstacle() : playerInventoryObstacle();
    if (obstacle != "") {
        Ui.toast(obstacle);
        return;
    }

    if (throughServer) {
        itemUseSend(entry.instance);
        return;
    }

    if (entry.action == "equip") {
        local lacking = itemGearObstacle(entry.instance);
        if (lacking != "") {
            Ui.toast(lacking);
            return;
        }

        itemGearPrepare(item);
        if (!equipItem(heroId, item)) {
            Ui.toast(tr("You cannot equip this."));
        }

        return;
    }

    if (entry.action == "unequip") {
        unequipItem(heroId, item);
        return;
    }

    if (entry.group == "document") {
        Ui.closeView("player.inventory");
    }

    useItemQueued(heroId, item);
}

function playerInventoryDrop(entry, amount) {
    if (entry.equipped || isPlayerDead(heroId)) {
        return;
    }

    CSharpProtocol.send(InventoryDropMessage(entry.instance, uiClamp(amount, 1, entry.amount)));
}
