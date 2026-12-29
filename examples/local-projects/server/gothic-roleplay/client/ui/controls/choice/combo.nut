// A field with hints to choose from.
class UiCombo extends UiInput {
    items = null;
    rows = 8;
    onPick = null;
    arrow = null;
    _found = null;

    constructor(options = null) {
        items = [];
        base.constructor(options);
    }

    function dropReferences() {
        base.dropReferences();
        items = [];
        _found = null;
    }

    function sidePx() {
        return uiPx(20);
    }

    function build() {
        base.build();
        arrow = box(UiTheme.texDown);
    }

    function isOpen() {
        return Ui.popup != null && Ui.popup.owner == this;
    }

    function paint() {
        base.paint();
        local size = uiPx(14);

        arrow.draw(
            rx + rw - size - uiPx(9),
            ry + (rh - size) / 2,
            size,
            size,
            isEnabled() ? (Ui.hover == this ? UiTheme.fieldHover : UiTheme.accent) : UiTheme.fieldDisabled
        );
    }

    function suggest(all = false) {
        local wanted = text.tolower();

        _found = items.filter(
            @(i, item) all || wanted == "" || uiItemText(item).tolower().find(wanted) != null
        );

        if (_found.len() == 0) {
            if (isOpen()) {
                Ui.closePopup();
            }

            return;
        }

        Ui.openPopup(this, UiPopupList({
            items = _found,
            rows = uiMin(rows, _found.len()),
            anchorTo = this,
            typing = true,
            onPick = function(index) {
                local combo = anchorTo;
                combo.pick(index);
            },
        }));
    }

    function pick(index) {
        local item = _found[index];
        Ui.closePopup();
        text = uiItemText(item);
        caret = anchor = text.len();
        repaint();

        if (onPick != null) {
            local handler = onPick;
            handler(this, item);
        }

        if (!destroyed) {
            base.notify();
        }
    }

    function notify() {
        suggest();
        base.notify();
    }

    function pressed(px, py) {
        if (px >= rx + rw - uiPx(28)) {
            suggest(true);
        } else {
            base.pressed(px, py);
        }
    }

    function key(code) {
        if (code == KEY_DOWN) {
            suggest(true);
            return true;
        }

        return base.key(code);
    }
}
