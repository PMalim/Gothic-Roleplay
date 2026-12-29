// What the unconscious hero sees: a darker world and a text saying what to wait for.
RescueFadeIn <- 1500;
RescueShade <- 95;
RescueColor <- [196, 92, 72, 255];

RescueScreen <- { since = 0, shade = null, banner = null };

function rescueScreenHidden() {
    local window = Ui.activeWindow();
    return isPlayerDead(heroId) != true
        || lobbyIsOpen()
        || NpcbEditor.visible
        || NpcbCam.on
        || (window != null && !(window instanceof ChatWindow));
}

function rescueScreenHide() {
    if (RescueScreen.banner != null) {
        RescueScreen.shade.hide();
        RescueScreen.banner.hide();
        RescueScreen.shade = null;
        RescueScreen.banner = null;
    }
}

function rescueScreenDraw(now) {
    if (RescueScreen.banner == null) {
        RescueScreen.shade = UiBox(UiTheme.texFill);
        RescueScreen.banner = TerritoryBanner();
    }

    local strength = uiClamp((now - RescueScreen.since) / RescueFadeIn.tofloat(), 0.0, 1.0);
    RescueScreen.shade.draw(0, 0, Ui.width, Ui.height, [0, 0, 0, (RescueShade * strength).tointeger()]);
    RescueScreen.banner.draw({
        name = tr("You are unconscious"),
        relation = tr("You will lie here until somebody heals you"),
        hint = tr("Others can do it with a healing potion or herb. The global and OOC chat still work."),
        color = RescueColor,
    }, strength);
}

addEventHandler("onRender", function() {
    local now = getTickCount();
    if (isPlayerDead(heroId) != true) {
        RescueScreen.since = now;
    }

    if (rescueScreenHidden()) {
        rescueScreenHide();
        return;
    }

    rescueScreenDraw(now);
});
