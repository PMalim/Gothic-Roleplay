// The row of active bonuses.
PlayerBonusRows <- 6;
PlayerBonusHarmful <- [214, 116, 96, 255];

PlayerBonusZoom <- 0.8;

class PlayerBonusView {
    times = null;
    badges = null;

    constructor(window) {
        times = [];
        badges = [];

        foreach (i, bonus in PlayerBonuses.active) {
            if (i < PlayerBonusRows) {
                add(window, bonus);
            }
        }

        refresh(getTickCount());
    }

    function add(parent, bonus) {
        local row = parent.add(UiRow({ gap = 6 }));
        local column = row.add(UiPanel({ flex = 1, gap = 0, scroll = "none" }));
        local heading = column.add(UiRow({ gap = 6 }));
        local title = bonus.stacks > 1 ? bonus.name + " x" + bonus.stacks : bonus.name;
        heading.add(label(title, bonus.harmful ? PlayerBonusHarmful : UiTheme.flatTitle, { flex = 1 }));
        times.append(heading.add(label("", UiTheme.flatValue, { w = 34 })));

        if (bonus.parts.len() > 0) {
            column.add(PlayerBonusParts({ parts = bonus.parts }));
        }

        badges.append(row.add(PlayerBonusBadge({
            w = PlayerBonusBadgeSize,
            h = PlayerBonusBadgeSize,
            instance = bonus.instance,
            file = bonus.icon,
            harmful = bonus.harmful,
        })));
    }

    function label(text, color, options) {
        options.text <- text;
        options.color <- color;
        options.align <- "right";
        options.zoom <- PlayerBonusZoom;
        options.shadow <- true;
        return UiText(options);
    }

    function refresh(now) {
        foreach (i, time in times) {
            if (i < PlayerBonuses.active.len()) {
                time.set({ text = playerBonusTime(PlayerBonuses.active[i].until - now) });
            }
        }
    }
}

Ui.view("player.bonuses", function(data) {
    local window = UiWindow({
        capture = false,
        closable = false,
        movable = false,
        frameless = true,
        safe = true,
        anchor = "bottom-right",
        x = 20,
        y = 80,
        w = 310,
        gap = 6,
        padding = 0,
        scroll = "none",
        responsive = { small = { w = 250 } },
    });

    window.tag = PlayerBonusView(window);
    return window;
});
