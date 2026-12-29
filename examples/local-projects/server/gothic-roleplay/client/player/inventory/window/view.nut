// The inventory window.
class PlayerInventoryView {
    entries = null;
    signature = null;
    group = 0;
    heading = null;
    side = null;
    slots = null;
    slotted = null;
    attributes = null;
    items = null;
    card = null;
    worn = null;

    constructor(window) {
        entries = [];
        local row = window.add(UiRow({ gap = 10, scroll = "none" }));
        side = PlayerInventorySide(this, row);
        buildMain(row);
        worn = PlayerInventoryWorn(this, row);
        card = PlayerInventoryCard(this, row);
        refresh();
    }

    function buildMain(parent) {
        local main = parent.add(UiCard({
            w = 436,
            padding = 22,
            gap = 8,
            scroll = "none",
            responsive = {
                medium = { w = 382, padding = 20 },
                small = { w = 336, padding = 16, gap = 6 },
            },
        }));

        heading = main.add(UiText({
            align = "center",
            color = UiTheme.flatTitle,
        }));

        main.add(UiOrnament());
        slots = PlayerInventorySlots(this, main);
        main.add(UiOrnament());
        attributes = PlayerInventoryAttributes(main);

        items = PlayerInventoryGrid(this, main);
    }

    function refresh() {
        worn.follow();
        local hero = playersHero();
        local current = playerItemEntries();
        local places = playerSlotItems();
        local text = hero.strength() + ";" + hero.dexterity() + ";" + ItemHand.instance + ";" + places.reduce(@(first, second) first + "," + second) + ";";

        foreach (entry in current) {
            text += entry.key + ":" + entry.amount + ";";
        }

        if (text == signature) {
            return;
        }

        signature = text;
        entries = current;
        attributes.show(hero, entries);
        slots.show(places, entries);
        worn.show();
        slotted = places;
        showGroup();
    }

    function openGroup(index) {
        if (index == group || index < 0 || index >= PlayerItemGroups.len()) {
            return;
        }

        group = index;
        items.reset();
        showGroup();
    }

    function showGroup() {
        local shown = PlayerItemGroups[group];
        heading.set({ text = tr("Inventory - ") + shown.title });
        side.show(group);
        items.show(entries.filter(@(i, entry) shown.id == "all" || entry.group == shown.id));
    }

    function reveal(key) {
        if (items.indexOfKey(key) == null) {
            foreach (entry in entries) {
                if (entry.key == key) {
                    openGroup(playerItemGroupOrder(entry.group));
                    break;
                }
            }
        }

        local index = items.indexOfKey(key);
        if (index != null) {
            items.pick(index);
        }
    }

    function revealInstance(instance) {
        if (instance != "") {
            reveal(instance + "|equipped");
        }
    }

    function act() {
        local entry = items.selected();
        if (entry != null) {
            playerInventoryAct(entry);
        }
    }

    function drop() {
        local entry = items.selected();
        if (entry != null) {
            playerInventoryDrop(entry, card.amountInput.value);
        }
    }

    function actOn(tile) {
        local index = items.grid.children.find(tile);
        if (index != null && index < items.entries.len()) {
            items.select(index);
            act();
        }
    }

    function key(code) {
        if (code == KEY_RETURN || code == KEY_NUMPADENTER) {
            act();
        } else if (code == KEY_PRIOR) {
            openGroup(group - 1);
        } else if (code == KEY_NEXT) {
            openGroup(group + 1);
        } else {
            items.move(code);
        }
    }
}
