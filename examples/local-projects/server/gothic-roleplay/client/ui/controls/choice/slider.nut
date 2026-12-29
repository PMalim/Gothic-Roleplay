// A value chosen by dragging.
class UiSlider extends UiElement {
    min = 0.0;
    max = 100.0;
    step = 1.0;
    value = 0.0;
    textFor = null;
    onChange = null;
    track = null;
    thumb = null;
    label = null;

    constructor(options = null) {
        interactive = true;
        focusable = true;
        base.constructor(options);
        value = snap(value);
    }

    function prefW() {
        return uiPx(200);
    }

    function build() {
        track = field();
        thumb = box(UiTheme.texDiamond);
        label = glyphs(UiTheme.font);
    }

    function snap(number) {
        if (step > 0) {
            number = min + floor((number - min) / step.tofloat() + 0.5) * step;
        }

        return uiClamp(number, min, max);
    }

    function textOf() {
        return textFor != null
            ? textFor(value)
            : (step >= 1 ? value.tointeger().tostring() : format("%.2f", value.tofloat()));
    }

    function trackW() {
        return uiMax(1, rw - uiPx(56));
    }

    function paint() {
        local size = uiPx(22);
        local width = trackW();
        local part = max > min ? (value - min) / (max - min).tofloat() : 0.0;
        track.draw(rx, ry + (rh - uiPx(14)) / 2, width, uiPx(14), fieldTint());

        thumb.draw(
            rx + ((width - size) * part).tointeger(),
            ry + (rh - size) / 2,
            size,
            size,
            isEnabled() ? (Ui.hover == this ? UiTheme.fieldHover : UiTheme.accent) : UiTheme.fieldDisabled
        );

        label.draw(rx + width + uiPx(10), ry + (rh - uiPx(18)) / 2, textOf(), textTint());
    }

    function setValue(number) {
        number = snap(number);
        if (number == value) {
            return;
        }

        value = number;
        repaint();

        if (onChange != null) {
            local handler = onChange;
            handler(this, value);
        }
    }

    function dragged(px, py) {
        local size = uiPx(22);

        setValue(
            min
                + (max - min)
                    * uiClamp((px - rx - size / 2) / uiMax(1, trackW() - size).tofloat(), 0.0, 1.0)
        );
    }

    function pressed(px, py) {
        dragged(px, py);
    }

    function key(code) {
        local by = step > 0 ? step : (max - min) / 100.0;
        if (code == KEY_LEFT || code == KEY_DOWN) {
            setValue(value - by);
        } else if (code == KEY_RIGHT || code == KEY_UP) {
            setValue(value + by);
        } else if (code == KEY_HOME) {
            setValue(min);
        } else if (code == KEY_END) {
            setValue(max);
        } else {
            return false;
        }

        return true;
    }
}
