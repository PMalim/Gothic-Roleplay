// The picture over the scene: black bars, darkness, what is said and the answers.
PrologueFadeTime <- 900.0;

class PrologueScreen extends UiElement {
    veil = null;
    bars = null;
    hint = null;
    subtitle = null;
    note = null;
    choices = null;
    notes = null;
    darkness = 1.0;
    wantsDark = true;
    canSkip = false;
    onSkip = null;
    onChoose = null;
    paintedAt = 0;

    constructor(options = null) {
        interactive = true;
        focusable = true;
        wantsKeys = true;
        notes = [];
        paintedAt = getTickCount();
        base.constructor(options);
        subtitle = add(DialogueSubtitle({ visible = false }));
        note = add(PrologueNote({ visible = false }));
        choices = add(DialogueChoices({ visible = false, options = [] }));
    }

    function build() {
        veil = box(UiTheme.texFill);
        bars = [box(UiTheme.texFill), box(UiTheme.texFill)];
        hint = glyphs(UiTheme.font);
    }

    function barHeight() {
        return rh / 9;
    }

    function layout() {
        local margin = uiPx(16);
        local width = uiMin(uiPx(1000), rw - 2 * uiPx(24));
        local bottom = ry + rh - margin;
        if (choices.visible) {
            local height = uiMin(choices.prefH(width), rh / 2);
            bottom -= height;
            choices.place(rx + (rw - width) / 2, bottom, width, height);
            bottom -= uiPx(8);
        } else {
            choices.conceal();
        }

        if (note.visible) {
            local height = note.prefH(width);
            bottom -= height;
            note.place(rx + (rw - width) / 2, bottom, width, height);
        } else {
            note.conceal();
        }

        if (subtitle.visible) {
            local wide = uiMin(uiPx(760), width);
            subtitle.place(rx + (rw - wide) / 2, ry + margin, wide, subtitle.prefH(wide));
        } else {
            subtitle.conceal();
        }
    }

    function paint() {
        if (darkness > 0.0) {
            veil.draw(rx, ry, rw, rh, [0, 0, 0, (darkness * 255).tointeger()]);
        } else {
            veil.hide();
        }

        bars[0].draw(rx, ry, rw, barHeight(), [0, 0, 0, 255]);
        bars[1].draw(rx, ry + rh - barHeight(), rw, barHeight(), [0, 0, 0, 255]);

        if (canSkip) {
            local text = tr("Space: skip");
            hint.draw(rx + rw - uiTextWidth(text, UiTheme.font) - uiPx(24), ry + rh - barHeight() / 2 - uiPx(8), text, UiTheme.flatDim);
        } else {
            hint.hide();
        }
    }

    function update(now) {
        local step = uiMin(100, now - paintedAt) / PrologueFadeTime;
        paintedAt = now;
        local wanted = wantsDark ? 1.0 : 0.0;
        if (darkness != wanted) {
            darkness = wantsDark ? uiMin(1.0, darkness + step) : uiMax(0.0, darkness - step);
            repaint();
        }
    }

    function isBlack() {
        return darkness >= 1.0;
    }

    function dark(on) {
        wantsDark = on;
    }

    function letSkip(on) {
        canSkip = on;
        repaint();
    }

    function say(speaker, text) {
        subtitle.set({ visible = text != "", speaker = speaker, text = text });
    }
}
