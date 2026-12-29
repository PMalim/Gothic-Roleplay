// Shows the dial of the day in the corner of the screen.
Daytime <- {
    enabled = true,
    refreshAt = 0,
    refreshEvery = 250,
};

function daytimeHour() {
    local time = getTime();
    return time.hour + time.min / 60.0;
}

function daytimeHidden() {
    return !Daytime.enabled || Ui.isOpen() || NpcbEditor.visible || NpcbCam.on;
}

Ui.view("player.daytime", function(data) {
    local window = UiWindow({
        capture = false,
        closable = false,
        movable = false,
        frameless = true,
        anchor = "bottom-left",
        x = 22,
        y = 22,
        w = DaytimeSize,
        minW = 64,
        minH = 64,
        gap = 0,
        padding = 0,
        scroll = "none",
    });

    window.tag = window.add(DaytimeDial({ hour = data != null ? data.tofloat() : daytimeHour() }));
    return window;
});

function daytimeRefresh() {
    local window = Ui.opened("player.daytime");
    if (daytimeHidden()) {
        if (window != null) {
            Ui.closeView("player.daytime");
        }

        return;
    }

    if (window == null) {
        Ui.open("player.daytime");
        return;
    }

    local hour = daytimeHour();
    if (hour != window.tag.hour) {
        window.tag.set({ hour = hour });
    }
}

addEventHandler("onRender", function() {
    local now = getTickCount();
    if (now >= Daytime.refreshAt) {
        Daytime.refreshAt = now + Daytime.refreshEvery;
        daytimeRefresh();
    }
});
