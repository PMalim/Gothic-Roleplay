// The name and the bar of health above a character.
FocusBarWidth <- 180;
FocusBarHeight <- 20;
FocusHintScale <- 0.7;
FocusBarSide <- 0.04;
FocusBarEdge <- 0.22;
FocusBarBack <- [255, 255, 255, 255];
FocusBarLost <- [255, 226, 150, 170];
FocusBarFill <- [255, 255, 255, 255];
FocusShadow <- [0, 0, 0, 220];

class FocusPlate {
    shadow = null;
    title = null;
    hintShadow = null;
    hint = null;
    back = null;
    lost = null;
    fill = null;

    target = -1;
    trail = 0.0;
    drawnAt = 0;
    height = 0;

    constructor() {
        shadow = UiGlyphs(UiTheme.font);
        title = UiGlyphs(UiTheme.font);
        hintShadow = UiGlyphs(UiTheme.font);
        hint = UiGlyphs(UiTheme.font);
        back = UiBox(UiTheme.texBarBack);
        lost = UiBox(UiTheme.texFill);
        fill = UiBox(UiTheme.texBar);
    }

    function draw(focus, centre, bottom, size, now) {
        local zoom = size * focus.near;
        local line = uiPx(UiTheme.lineHeight * zoom);
        local y = bottom;

        if (focus.health >= 0) {
            local bar = uiMax(8, uiPx(FocusBarHeight * zoom));
            y -= bar;
            drawBar(focus, centre, y, bar, zoom, now);
            y -= uiPx(2 * zoom);
        } else {
            hideBar();
        }

        if (focus.hint != "") {
            y -= uiPx(UiTheme.lineHeight * zoom * FocusHintScale);
            drawText(hintShadow, hint, focus.hint, centre, y, UiTheme.flatText, zoom * FocusHintScale);
        } else {
            hintShadow.hide();
            hint.hide();
        }

        y -= line;
        drawText(shadow, title, focus.name, centre, y, focus.color, zoom * 1.1);
        target = focus.id;
        height = bottom - y;
        drawnAt = now;
    }

    function drawText(dark, light, text, centre, y, color, zoom) {
        local x = centre - uiTextWidth(text, UiTheme.font, zoom) / 2;
        local step = uiMax(1, uiPx(1.5 * zoom));
        dark.draw(x + step, y + step, text, FocusShadow, zoom);
        light.draw(x, y, text, color, zoom);
    }

    function drawBar(focus, centre, y, height, zoom, now) {
        if (focus.id != target || !back.shown) {
            trail = focus.health;
        }

        local passed = uiMin(100, now - drawnAt) / 1000.0;
        trail = uiMax(focus.health, trail - passed * 0.6);

        local width = uiPx(FocusBarWidth * zoom);
        local x = centre - width / 2;
        local side = (width * FocusBarSide + 0.5).tointeger();
        local border = uiMax(1, (height * FocusBarEdge + 0.5).tointeger());
        local room = width - 2 * side;
        local inner = height - 2 * border;
        local life = (room * focus.health + 0.5).tointeger();
        if (focus.health > 0) {
            life = uiMax(1, life);
        }

        local gone = (room * trail + 0.5).tointeger() - life;
        back.draw(x, y, width, height, FocusBarBack);
        fill.draw(x + side, y + border, life, inner, FocusBarFill);
        lost.draw(x + side + life, y + border, gone, inner, FocusBarLost);
    }

    function hideBar() {
        foreach (part in [back, lost, fill]) {
            part.hide();
        }
    }

    function hide() {
        hideBar();
        foreach (part in [shadow, title, hintShadow, hint]) {
            part.hide();
        }

        target = -1;
    }

    function shown() {
        return title.shown;
    }
}
