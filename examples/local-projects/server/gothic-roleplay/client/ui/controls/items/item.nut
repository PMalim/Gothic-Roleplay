// A model of an item from the game.
class UiItem extends UiElement {
    instance = "";
    amount = 0;
    selected = false;
    marked = false;
    onClick = null;
    slot = null;
    item = null;
    label = null;
    stamp = null;

    constructor(options = null) {
        interactive = true;
        base.constructor(options);
    }

    function prefW() {
        return uiPx(64);
    }

    function prefH(width) {
        return uiPx(64);
    }

    function build() {
        slot = field();
        item = UiItemView();
        _views.append(item);
        label = glyphs(UiTheme.font);
        stamp = box(UiTheme.texFill);
    }

    function slotTint() {
        if (selected || Ui.hover == this) {
            return UiTheme.fieldHover;
        }

        return marked ? UiTheme.accent : UiTheme.field;
    }

    function paint() {
        slot.draw(
            rx,
            ry,
            rw,
            rh,
            slotTint()
        );

        local inset = rw / 10;

        item.draw(
            rx + inset,
            ry + inset,
            rw - 2 * inset,
            rh - 2 * inset,
            instance,
            Ui.hover == this
        );

        local count = amount > 1 ? amount.tostring() : "";

        label.draw(
            rx + rw - uiTextWidth(count, UiTheme.font) - uiPx(8),
            ry + rh - uiPx(24),
            count,
            UiTheme.text
        );

        if (marked) {
            stamp.draw(rx + uiPx(8), ry + uiPx(8), uiPx(9), uiPx(9), UiTheme.accent);
        } else {
            stamp.hide();
        }
    }

    function released(px, py, inside) {
        if (inside && isEnabled() && onClick != null) {
            local handler = onClick;
            handler(this);
        }
    }
}

class UiItemView {
    view = null;
    shown = false;

    function draw(x, y, w, h, instance, lit) {
        if (instance == "") {
            hide();
            return;
        }

        if (view == null) {
            view = ItemRender(0, 0, 64, 64, instance);
            Ui._restack = true;
        }

        if (view.instance != instance) {
            view.instance = instance;
        }

        view.setPositionPx(x, y);
        view.setSizePx(w, h);
        view.lightingswell = lit;
        view.visible = true;
        shown = true;
    }

    function hide() {
        if (shown) {
            view.visible = false;
            shown = false;
        }
    }

    function top() {
        if (view != null) {
            view.top();
        }
    }

    function release() {
        hide();
        view = null;
    }
}
