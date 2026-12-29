// Words of an NPC in a bubble just above its name: the font grows with the screen and with the setting "names".
NpcbSpeech <- {
    color = [214, 208, 196, 255],
    back = [14, 14, 15, 205],
    zoom = 0.8,
    width = 300,
    side = 10,
    edge = 6,
    tail = 6,
    gap = 3,
};

class NpcbSpeechText {
    text = "";
    zoom = 1.0;
    rows = null;
    wrapped = null;
    wrappedAt = 0.0;
    back = null;
    tail = null;
    lights = null;

    constructor() {
        rows = [];
        back = UiBox(UiTheme.texFill);
        tail = [];
        lights = [];
    }

    function say(value, size) {
        text = value;
        zoom = size;
    }

    function wrap() {
        if (wrapped == text && wrappedAt == Ui.scale) {
            return;
        }

        wrapped = text;
        wrappedAt = Ui.scale;
        rows = text == "" ? [] : uiWrap(text, UiTheme.font, uiPx(NpcbSpeech.width));

        while (lights.len() < rows.len()) {
            lights.append(UiGlyphs(UiTheme.font));
        }

        hideFrom(rows.len());
    }

    function widest() {
        local width = 0;
        foreach (row in rows) {
            width = uiMax(width, uiTextWidth(row, UiTheme.font, zoom));
        }

        return width;
    }

    // The tip of the bubble is at "bottom".
    function draw(centre, bottom) {
        wrap();
        if (rows.len() == 0) {
            hide();
            return;
        }

        local line = uiPx(UiTheme.lineHeight * zoom);
        local side = uiPx(NpcbSpeech.side * zoom);
        local edge = uiPx(NpcbSpeech.edge * zoom);
        local width = widest() + 2 * side;
        local height = rows.len() * line + 2 * edge;
        local floor = bottom - uiMax(3, uiPx(NpcbSpeech.tail * zoom));
        back.draw(centre - width / 2, floor - height, width, height, NpcbSpeech.back);
        drawTail(centre, floor, bottom);

        local y = floor - height + edge;
        foreach (index, row in rows) {
            local x = centre - uiTextWidth(row, UiTheme.font, zoom) / 2;
            lights[index].draw(x, y, row, NpcbSpeech.color, zoom);
            y += line;
        }
    }

    // A triangle of strips one pixel high.
    function drawTail(centre, top, bottom) {
        local strips = bottom - top;
        while (tail.len() < strips) {
            tail.append(UiBox(UiTheme.texFill));
        }

        foreach (index, strip in tail) {
            local half = strips - index;
            strip.draw(centre - half, top + index, 2 * half, index < strips ? 1 : 0, NpcbSpeech.back);
        }
    }

    function hideFrom(first) {
        for (local i = first; i < lights.len(); i++) {
            lights[i].hide();
        }
    }

    function hide() {
        hideFrom(0);
        back.hide();
        foreach (strip in tail) {
            strip.hide();
        }
    }

    function release() {
        back.release();
        foreach (part in tail) {
            part.release();
        }

        foreach (glyphs in lights) {
            glyphs.release();
        }

        tail = [];
        lights = [];
        rows = [];
    }
}

function npcbSpeechZoom(npc) {
    return NpcbSpeech.zoom * Focus.size * focusNear(npc);
}

// Room for the name under the bubble, and for the health bar when it is there. The same with and without the name, so the bubble does not jump.
function npcbSpeechRoom(npc) {
    local name = uiPx(UiTheme.lineHeight * Focus.size * focusNear(npc));
    local plate = Focus.plate != null && Focus.plate.shown() && Focus.plate.target == npc ? Focus.plate.height : 0;
    return uiMax(name, plate) + uiPx(NpcbSpeech.gap);
}
