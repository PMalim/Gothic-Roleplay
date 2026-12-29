// The side of the window with the hero.
class PlayerInventorySide {
    view = null;
    buttons = null;

    constructor(owner, parent) {
        view = owner.weakref();
        buttons = [];
        build(parent);
    }

    function build(parent) {
        local part = this;
        local side = parent.add(UiPanel({
            w = 40,
            h = "100%",
            gap = 6,
            scroll = "none",
            responsive = { small = { w = 36 } },
        }));

        foreach (i, item in PlayerItemGroups) {
            buttons.append(side.add(UiFlatButton({
                icon = item.icon,
                tooltip = item.title,
                h = 40,
                solid = true,
                tag = i,
                responsive = { small = { h = 36 } },
                onClick = @(button) part.view.openGroup(button.tag),
            })));
        }
    }

    function show(group) {
        foreach (i, button in buttons) {
            button.set({ active = i == group });
        }
    }
}
