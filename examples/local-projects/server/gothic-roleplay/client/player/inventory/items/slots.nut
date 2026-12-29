// Items under the keys 1-9, as the game keeps them.
PlayerSlotCount <- 9;
PlayerFirstSpellSlot <- 2;

function playerSlotItems() {
    local slots = [getPlayerMeleeWeapon(heroId), getPlayerRangedWeapon(heroId)];

    for (local place = 0; place < PlayerSlotCount - PlayerFirstSpellSlot; place++) {
        slots.append(getPlayerSpell(heroId, place));
    }

    return slots.map(@(item) item != null ? item.instance : "");
}
