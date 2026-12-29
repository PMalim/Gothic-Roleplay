// A checkbox that looks like a switch.
class UiSwitch extends UiCheckbox {
    function prefW() {
        return uiTextWidth(text, UiTheme.font) + uiPx(54);
    }

    function paint() {
        local trackWidth = uiPx(42);
        local trackHeight = uiPx(18);
        local y = ry + (rh - trackHeight) / 2;
        local inset = uiPx(4);
        local knob = uiPx(15);
        frame.draw(rx, y, trackWidth, trackHeight, fieldTint());

        mark.draw(
            checked ? rx + trackWidth - knob - inset : rx + inset,
            y + inset,
            knob,
            trackHeight - 2 * inset,
            !isEnabled() ? UiTheme.disabled : (checked ? UiTheme.accent : UiTheme.muted)
        );

        label.draw(
            rx + uiPx(51),
            ry + (rh - uiPx(18)) / 2,
            uiEllipsis(text, UiTheme.font, rw - uiPx(51)),
            textTint()
        );
    }
}
