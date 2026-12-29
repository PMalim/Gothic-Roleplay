// The grid of items.
class PlayerInventoryGrid {
    view = null;
    grid = null;
    entries = null;
    selectedKey = "";
    selectedIndex = 0;
    clickedKey = "";
    clickedAt = 0;

    constructor(owner, parent) {
        view = owner.weakref();
        entries = [];

        grid = parent.add(UiGrid({
            columns = PlayerGridColumns,
            gap = 8,
            h = playerGridHeight(72, 8),
            responsive = {
                medium = { h = playerGridHeight(62, 8) },
                small = { gap = 6, h = playerGridHeight(56, 6) },
            },
        }));
    }

    function reset() {
        selectedIndex = 0;
        selectedKey = "";
        grid.scrollTo(0);
    }

    function show(list) {
        entries = list;
        fill();
        keepSelection();
    }

    function fill() {
        local part = this;
        local rows = (entries.len() + PlayerGridColumns - 1) / PlayerGridColumns;
        local places = uiMax(PlayerGridRows, rows) * PlayerGridColumns;

        while (grid.children.len() > places) {
            grid.children.top().destroy();
        }

        while (grid.children.len() < places) {
            grid.add(UiFlatItem(playerBox(72, 62, 56, {
                onClick = @(tile) part.clicked(tile),
            })));
        }

        foreach (i, tile in grid.children) {
            local entry = i < entries.len() ? entries[i] : null;

            tile.set({
                instance = entry != null ? entry.instance : "",
                amount = entry != null ? entry.amount : 0,
                badge = badgeOf(entry),
                marked = entry != null && entry.equipped,
                tooltip = entry != null ? entry.title : "",
                tag = entry != null ? entry.key : null,
                interactive = entry != null,
            });
        }
    }

    function badgeOf(entry) {
        local slot = entry != null && entry.equipped ? view.slotted.find(entry.instance) : null;
        return slot != null ? (slot + 1).tostring() : "";
    }

    function keepSelection() {
        local index = find(@(entry) entry.key == selectedKey);

        if (index == null && selectedKey != "") {
            local instance = split(selectedKey, "|")[0];
            index = find(@(entry) entry.instance == instance);
        }

        select(index != null ? index : uiMin(selectedIndex, entries.len() - 1));
    }

    function find(matches) {
        foreach (i, entry in entries) {
            if (matches(entry)) {
                return i;
            }
        }

        return null;
    }

    function indexOfKey(key) {
        return find(@(entry) entry.key == key);
    }

    function selected() {
        return selectedIndex >= 0 && selectedIndex < entries.len()
            ? entries[selectedIndex]
            : null;
    }

    function select(index) {
        selectedIndex = uiMax(0, index);
        local entry = selected();
        local changed = entry == null || entry.key != selectedKey;
        selectedKey = entry != null ? entry.key : "";

        foreach (i, tile in grid.children) {
            tile.set({ selected = entry != null && i == selectedIndex });
        }

        view.card.show(entry, changed);
    }

    function pick(index) {
        select(index);
        grid.reveal(grid.children[index]);
    }

    function clicked(tile) {
        local now = getTickCount();
        local twice = tile.tag == clickedKey && now - clickedAt < 400;
        local key = tile.tag;

        clickedKey = twice ? "" : key;
        clickedAt = now;
        select(indexOfKey(key));

        if (twice) {
            view.act();
        }
    }

    function move(code) {
        local steps = {};
        steps[KEY_LEFT] <- -1;
        steps[KEY_RIGHT] <- 1;
        steps[KEY_UP] <- -PlayerGridColumns;
        steps[KEY_DOWN] <- PlayerGridColumns;

        if (!(code in steps) || entries.len() == 0) {
            return;
        }

        local index = uiClamp(selectedIndex + steps[code], 0, entries.len() - 1);
        pick(index);
    }
}
