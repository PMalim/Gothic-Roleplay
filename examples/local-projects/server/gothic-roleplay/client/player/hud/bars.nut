// One bar of the main interface: a dark ground in a gold frame, filled with the texture of Gothic's own bar.

// The part of Gothic's bar texture without its border.
VitalBarPart <- { x = 0.02, y = 0.2, w = 0.96, h = 0.6 };

VitalEdge <- [8, 7, 6, 255];
VitalRim <- [176, 134, 62, 255];
VitalGround <- [14, 12, 11, 225];
VitalAlarm <- [226, 62, 42, 255];
VitalLost <- [214, 176, 116, 170];
VitalShine <- [255, 236, 206, 46];
VitalShade <- [0, 0, 0, 56];
VitalNumberZoom <- 0.8;

class VitalBar {
    kind = null;
    edge = null;
    back = null;
    body = null;
    fill = null;
    lost = null;
    shine = null;
    shade = null;
    rim = null;
    number = null;

    constructor(host, barKind) {
        kind = barKind;
        back = host.box(UiTheme.texFill);
        body = host.box(UiTheme.texFill);
        fill = host.box(kind.texture);
        lost = host.box(UiTheme.texFill);
        shine = host.box(UiTheme.texFill);
        shade = host.box(UiTheme.texFill);
        edge = host.outline();
        rim = host.outline();
        if (kind.numbered) {
            number = host.glyphs(UiTheme.font);
        }
    }

    // "level" is what there is now, "trail" what there was a moment ago.
    function draw(x, y, width, level, trail, text, alarm) {
        local height = uiPx(kind.h);
        local thin = uiMax(1, uiPx(1));
        local frame = 2 * thin;
        local room = width - 2 * frame;
        local inner = height - 2 * frame;
        local full = (room * uiMin(level, trail) + 0.5).tointeger();
        if (level > 0.0) {
            full = uiMax(1, full);
        }

        back.draw(x, y, width, height, VitalGround);
        body.draw(x + frame, y + frame, full, inner, kind.color);
        fill.crop(VitalBarPart.x, VitalBarPart.y, VitalBarPart.w * full / room.tofloat(), VitalBarPart.h);
        fill.draw(x + frame, y + frame, full, inner, kind.grain);
        lost.draw(x + frame + full, y + frame, (room * trail + 0.5).tointeger() - full, inner, VitalLost);

        // A thin light above and a shadow below give the bar some depth.
        shine.draw(x + frame, y + frame, full, thin, VitalShine);
        shade.draw(x + frame, y + frame + inner / 2, full, inner - inner / 2, VitalShade);
        rim.draw(x, y, width, height, thin, vitalMix(VitalRim, VitalAlarm, alarm));
        edge.draw(x + thin, y + thin, width - 2 * thin, height - 2 * thin, thin, VitalEdge);

        if (number != null) {
            local left = x + (width - uiTextWidth(text, UiTheme.font, VitalNumberZoom)) / 2;
            number.draw(left, y + (height - uiPx(UiTheme.lineHeight * VitalNumberZoom)) / 2, text, UiTheme.flatText, VitalNumberZoom);
        }
    }
}

// The round sign at the end of a bar, in the same gold ring as the signs of the chat.
class VitalBadge {
    ground = null;
    ring = null;
    icon = null;

    constructor(host, file) {
        ground = host.box(UiTheme.texBadge);
        icon = host.box(file);
        ring = host.box(UiTheme.texBadgeRing);
    }

    function draw(x, y, size, color, alarm) {
        local inset = size * 27 / 100;
        ground.draw(x, y, size, size, VitalEdge);
        icon.draw(x + inset, y + inset, size - 2 * inset, size - 2 * inset, color);
        ring.draw(x, y, size, size, vitalMix(UiTheme.flatGold, VitalAlarm, alarm));
    }
}

function vitalMix(from, to, share) {
    local mixed = clone from;
    foreach (i, part in from) {
        mixed[i] = (part + (to[i] - part) * share + 0.5).tointeger();
    }

    return mixed;
}
