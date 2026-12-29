// A field for a number with buttons up and down.
class UiNumber extends UiInput {
    min = 0;
    max = 100;
    step = 1;
    value = 0;
    up = null;
    down = null;

    constructor(options = null) {
        filter = "number";
        maxLength = 16;
        base.constructor(options);
        value = uiClamp(value, min, max);
        text = show(value);
        caret = anchor = text.len();
    }

    function whole() {
        return typeof step == "integer" && typeof min == "integer";
    }

    function show(number) {
        return whole() ? number.tointeger().tostring() : format("%.2f", number.tofloat());
    }

    function prefW() {
        return uiPx(110);
    }

    function sidePx() {
        return uiPx(20);
    }

    function build() {
        base.build();
        up = box(UiTheme.texUp);
        down = box(UiTheme.texDown);
    }

    function paint() {
        base.paint();
        local size = uiPx(11);
        local x = rx + rw - size - uiPx(9);
        local tint = isEnabled() ? UiTheme.fieldHover : UiTheme.fieldDisabled;
        up.draw(x, ry + rh / 2 - size, size, size, tint);
        down.draw(x, ry + rh / 2 + uiPx(1), size, size, tint);
    }

    function notify() {
        local typed = null;
        try {
            typed = whole() ? text.tointeger() : text.tofloat();
        } catch (error) {
            return;
        }

        assign(uiClamp(typed, min, max));
    }

    function assign(number) {
        if (number == value) {
            return;
        }

        value = number;
        if (onChange != null) {
            local handler = onChange;
            handler(this, value);
        }
    }

    function setValue(number) {
        number = uiClamp(whole() ? number.tointeger() : number.tofloat(), min, max);
        text = show(number);
        caret = anchor = text.len();
        repaint();
        assign(number);
    }

    function focused(on) {
        if (!on && !destroyed) {
            setValue(value);
        }

        base.focused(on);
    }

    function pressed(px, py) {
        if (px < rx + rw - uiPx(24)) {
            base.pressed(px, py);
            return;
        }

        setValue(value + (py < ry + rh / 2 ? step : -step));
    }

    function dragged(px, py) {
        if (px < rx + rw - uiPx(24)) {
            base.dragged(px, py);
        }
    }

    function wheel(direction) {
        if (Ui.focus != this) {
            return false;
        }

        setValue(value + (direction > 0 ? step : -step));
        return true;
    }

    function key(code) {
        if (code == KEY_UP) {
            setValue(value + step);
            return true;
        }

        if (code == KEY_DOWN) {
            setValue(value - step);
            return true;
        }

        return base.key(code);
    }
}
