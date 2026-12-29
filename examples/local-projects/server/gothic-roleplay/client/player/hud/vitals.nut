// Health, stamina and mana at the bottom of the screen.
VitalBadgeSize <- 40;
VitalBarWidth <- 214;
VitalMiddle <- 8;
VitalRowGap <- 4;
// The badges cover the ends of the bars by this much.
VitalOverlap <- 7;
VitalLowHealth <- 0.25;
VitalSpeed <- 6.0;

// Health and mana side by side, a thin bar of stamina under both.
VitalKinds <- [
    {
        h = 24,
        texture = UiTheme.texBar,
        color = [112, 24, 20, 255],
        grain = [200, 150, 140, 120],
        icon = UiTheme.texHeart,
        ink = [170, 56, 44, 255],
        numbered = true,
        value = @() getPlayerHealth(heroId),
        max = @() getPlayerMaxHealth(heroId),
        warns = true,
    },
    {
        h = 11,
        texture = UiTheme.texBarStamina,
        color = [160, 118, 42, 255],
        grain = [220, 190, 140, 110],
        icon = "",
        ink = null,
        numbered = false,
        value = @() PlayerStamina.value,
        max = @() PlayerStamina.max,
        warns = false,
    },
    {
        h = 24,
        texture = UiTheme.texBarMana,
        color = [30, 52, 96, 255],
        grain = [120, 130, 170, 60],
        icon = UiTheme.texDrop,
        ink = [88, 116, 166, 255],
        numbered = true,
        value = @() getPlayerMana(heroId),
        max = @() getPlayerMaxMana(heroId),
        warns = false,
    },
];

function vitalLevel(value, max) {
    return max > 0 ? uiClamp(value / max.tofloat(), 0.0, 1.0) : 0.0;
}

class VitalSigns extends UiElement {
    bars = null;
    badges = null;
    limits = null;
    levels = null;
    trails = null;
    values = null;
    alarm = 0.0;

    function build() {
        bars = [];
        foreach (kind in VitalKinds) {
            bars.append(VitalBar(this, kind));
        }

        badges = {};
        foreach (i, kind in VitalKinds) {
            if (kind.icon != "") {
                badges[i] <- VitalBadge(this, kind.icon);
            }
        }
    }

    function prefW() {
        return 2 * (uiPx(VitalBadgeSize) - uiPx(VitalOverlap) + uiPx(VitalBarWidth)) + uiPx(VitalMiddle);
    }

    function prefH(width) {
        return uiMax(uiPx(VitalBadgeSize), uiPx(VitalKinds[0].h) + uiPx(VitalRowGap) + uiPx(VitalKinds[1].h));
    }

    function read(passed) {
        local isFirst = levels == null;
        local before = alarm;
        local changed = isFirst;
        if (isFirst) {
            levels = [];
            trails = [];
            values = [];
            limits = [];
        }

        foreach (i, kind in VitalKinds) {
            local value = kind.value();
            local limit = kind.max();
            local wanted = vitalLevel(value, limit);
            if (isFirst) {
                levels.append(wanted);
                trails.append(wanted);
                values.append(value);
                limits.append(limit);
                continue;
            }

            if (value != values[i] || limit != limits[i]) {
                values[i] = value;
                limits[i] = limit;
                changed = true;
            }

            if (levels[i] != wanted) {
                levels[i] = wanted;
                changed = true;
            }

            if (trails[i] != wanted) {
                local step = (wanted - trails[i]) * uiMin(1.0, passed * VitalSpeed / 1000.0);
                trails[i] = fabs(wanted - trails[i]) < 0.004 ? wanted : trails[i] + step;
                changed = true;
            }

            if (kind.warns) {
                alarm = value > 0 && wanted < VitalLowHealth ? 0.5 + 0.5 * sin(getTickCount() / 160.0) : 0.0;
            }
        }

        if (changed || alarm != before) {
            repaint();
        }
    }

    function paint() {
        if (levels == null) {
            return;
        }

        local size = uiPx(VitalBadgeSize);
        local width = uiPx(VitalBarWidth);
        local start = rx + size - uiPx(VitalOverlap);
        local end = rx + rw - size + uiPx(VitalOverlap);
        local tall = uiPx(VitalKinds[0].h);
        local top = ry + (rh - tall - uiPx(VitalRowGap) - uiPx(VitalKinds[1].h)) / 2;

        drawBar(0, start, top, width);
        drawBar(2, end - width, top, width);
        drawBar(1, start, top + tall + uiPx(VitalRowGap), end - start);
        drawBadge(0, rx, ry + (rh - size) / 2, size);
        drawBadge(2, rx + rw - size, ry + (rh - size) / 2, size);
    }

    function drawBar(i, x, y, width) {
        local text = values[i] + " / " + limits[i];
        bars[i].draw(x, y, width, levels[i], trails[i], text, alarmOf(i));
    }

    function drawBadge(i, x, y, size) {
        badges[i].draw(x, y, size, VitalKinds[i].ink, alarmOf(i));
    }

    function alarmOf(i) {
        return VitalKinds[i].warns ? alarm : 0.0;
    }

    function dropReferences() {
        bars = null;
        badges = null;
        base.dropReferences();
    }
}

Vitals <- {
    enabled = true,
    readAt = 0,
};

function vitalsHidden() {
    if (!Vitals.enabled || NpcbEditor.visible || NpcbCam.on) {
        return true;
    }

    local window = Ui.activeWindow();
    return window != null && !(window instanceof ChatWindow);
}

Ui.view("player.vitals", function(data) {
    local signs = VitalSigns();
    signs.read(0);

    local window = UiWindow({
        capture = false,
        closable = false,
        movable = false,
        frameless = true,
        safe = true,
        anchor = "bottom",
        y = 18,
        w = signs.prefW() / Ui.scale,
        minW = 100,
        minH = 40,
        gap = 0,
        padding = 0,
        scroll = "none",
    });

    window.tag = window.add(signs);
    return window;
});

addEventHandler("onRender", function() {
    local now = getTickCount();
    local passed = now - Vitals.readAt;
    Vitals.readAt = now;

    local window = Ui.opened("player.vitals");
    if (vitalsHidden()) {
        if (window != null) {
            Ui.closeView("player.vitals");
        }

        return;
    }

    if (window == null) {
        Ui.open("player.vitals");
        return;
    }

    window.tag.read(passed);
});
