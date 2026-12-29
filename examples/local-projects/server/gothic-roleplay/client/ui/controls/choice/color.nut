// Choosing a colour with three sliders.
class UiColor extends UiPanel {
    value = null;
    onChange = null;
    swatch = null;
    sliders = null;

    constructor(options = null) {
        value = [255, 255, 255];
        sliders = [];
        gap = 2;
        base.constructor(options);
        value = clone value;
        swatch = add(UiSwatch({ h = 20 }));
        local me = weakref();

        foreach (i, name in ["R", "G", "B"]) {
            local channel = i;

            local slider = UiSlider({
                min = 0,
                max = 255,
                value = value[i],
                onChange = function(changed, level) {
                    me.ref().channelChanged(channel, level.tointeger());
                },
            });

            sliders.append(slider);
            local line = add(UiRow());
            line.add(UiText({ text = name, w = 18 }));
            line.add(slider);
        }

        refresh();
    }

    function dropReferences() {
        base.dropReferences();
        sliders = [];
        swatch = null;
    }

    function refresh() {
        swatch.color = [value[0], value[1], value[2], 255];
        swatch.repaint();
    }

    function channelChanged(channel, level) {
        value[channel] = level;
        refresh();

        if (onChange != null) {
            local handler = onChange;
            handler(this, clone value);
        }
    }

    function setValue(rgb) {
        foreach (i, slider in clone sliders) {
            slider.setValue(rgb[i]);
        }
    }
}

class UiSwatch extends UiElement {
    color = null;
    frame = null;
    fill = null;

    function build() {
        frame = field();
        fill = box(UiTheme.texFill);
    }

    function paint() {
        local inset = uiPx(3);
        frame.draw(rx, ry, rw, rh, UiTheme.field);
        fill.draw(rx + inset, ry + inset, rw - 2 * inset, rh - 2 * inset, color);
    }
}
