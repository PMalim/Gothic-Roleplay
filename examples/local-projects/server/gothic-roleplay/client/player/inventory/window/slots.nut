// The row of slots 1-9.
class PlayerInventorySlots {
    view = null;
    tiles = null;
    names = null;

    constructor(owner, parent) {
        view = owner.weakref();
        tiles = [];
        names = [tr("Melee weapon"), tr("Ranged weapon")];
        build(parent);
    }

    function build(parent) {
        local part = this;
        local row = parent.add(UiRow({ gap = 5 }));
        row.add(UiSpacer());

        for (local i = 0; i < PlayerSlotCount; i++) {
            tiles.append(row.add(UiSlot(playerBox(39, 34, 29, {
                number = (i + 1).tostring(),
                onClick = @(tile) part.view.revealInstance(tile.instance),
            }))));
        }

        row.add(UiSpacer());
    }

    function show(slots, entries) {
        foreach (i, instance in slots) {
            tiles[i].set({ instance = instance, amount = 0, tooltip = nameOf(i) });

            foreach (entry in entries) {
                if (instance != "" && entry.instance == instance && entry.equipped) {
                    tiles[i].set({ amount = entry.amount, tooltip = entry.title });
                }
            }
        }
    }

    function nameOf(index) {
        return index < names.len() ? names[index] : tr("Rune or scroll");
    }
}
