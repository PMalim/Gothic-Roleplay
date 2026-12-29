// An example of a grid with items.
Ui.view("demo.inventory", function(data) {
    local window = UiWindow({
        title = tr("Inventory"),
        w = "55%",
        h = "65%",
        minW = 420,
        resizable = true,
        responsive = { small = { w = "96%", h = "92%" }, medium = { w = "75%", h = "80%" } },
    });

    local columns = window.add(UiRow({ stackBelow = 600, flex = 1, gap = 14 }));
    local grid = columns.add(UiGrid({ columns = 12, minColumn = 68, gap = 6, flex = 3 }));
    local side = columns.add(UiGroup({ title = tr("Item"), flex = 2 }));
    local name = side.add(UiText({ text = tr("Choose an item"), color = UiTheme.title }));

    side.add(UiText({
        text = tr("The description wraps to the width of the column, and the panel scrolls when there is no room."),
        wrap = true,
    }));

    side.add(uiField(tr("Amount"), UiNumber({ value = 1, min = 1, max = 99, w = 100 }), 70, 180));
    side.add(UiButton({ text = tr("Use"), onClick = @(button) Ui.toast(name.text) }));

    local kinds = [
        "ITMW_1H_VLK_DAGGER",
        "ITRW_BOW_L_01",
        "ITPO_HEALTH_01",
        "ITFO_APPLE",
        "ITMI_GOLD",
    ];

    local picked = { slot = null };

    for (local i = 0; i < 40; i++) {
        grid.add(UiItem({
            instance = kinds[i % kinds.len()],
            amount = i % 7,
            w = 68,
            h = 68,
            tooltip = kinds[i % kinds.len()],
            onClick = function(slot) {
                if (picked.slot != null) {
                    picked.slot.set({ selected = false });
                }

                picked.slot = slot.weakref();
                slot.set({ selected = true });
                name.set({ text = slot.instance });
            },
        }));
    }

    return window;
});
