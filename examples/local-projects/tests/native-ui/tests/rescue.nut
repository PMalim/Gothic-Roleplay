function place(id, x, dead) {
    fakePerson(id, "Obcy" + id);
    FakeGame.people[id].near = true;
    FakeGame.people[id].position = { x = x, y = 0.0, z = 0.0 };
    FakeGame.people[id].dead <- dead;
}

function sentAfter(action) {
    local before = FakeGame.sent.len();
    action();
    return FakeGame.sent.len() > before ? FakeGame.sent.top() : null;
}

function finding() {
    local here = getPlayerPosition(heroId);
    place(1, here.x + 200.0, true);
    place(2, here.x + 100.0, false);
    foreach (id in [1, 2]) {
        FakeGame.people[id].position.y = here.y;
        FakeGame.people[id].position.z = here.z;
    }

    FakeGame.focus = 1;
    local sent = sentAfter(@() tap(KEY_LCONTROL));
    frame();
    check("Ctrl on the unconscious asks the server at once", sent != null && "meet" in sent && sent.meet == 1 && !Ui.isOpen());

    FakeGame.focus = -1;
    sent = sentAfter(@() tap(KEY_LCONTROL));
    check("works without the focus of the game", sent != null && "meet" in sent && sent.meet == 1);

    playersGet(2).key = "bbbb";
    FakeGame.focus = 2;
    tap(KEY_LCONTROL);
    frame();
    check("a healthy person gets the usual window", Ui.opened("player.meet") != null);
    tap(KEY_ESCAPE);

    FakeGame.focus = -1;
    FakeGame.people[1].position.x = here.x + 900.0;
    check("too far to help", rescueTarget() == null);
    FakeGame.people[1].position.x = here.x + 200.0;
    check("the plate says what to do", focusHint(playersGet(1)) == tr("Unconscious  [Ctrl] Heal"));
    FakeGame.people[1].dead = false;
    check("nobody to help once they are up", rescueTarget() == null);
}

function skip(time) {
    for (local passed = 0; passed < time; passed += 100) {
        frame(100);
    }
}

function lying() {
    skip(200);
    check("nothing on the screen of the healthy", RescueScreen.banner == null);
    FakeGame.dead = true;
    skip(RescueFadeIn + 200);
    local banner = RescueScreen.banner;
    check("the unconscious sees what to wait for", banner != null && banner.shown()
        && banner.parts[0].light.text == tr("You are unconscious")
        && banner.parts[2].light.shown);
    local shade = RescueScreen.shade;
    check("the world is darker", shade.shown && shade.w == Ui.width && shade.h == Ui.height);
    local hint = banner.parts[2].light;
    check("the hint fits on the screen", hint.x >= 0 && hint.x + uiTextWidth(hint.text, UiTheme.font, TerritoryBannerHintZoom) <= Ui.width);

    Ui.open("menu.main");
    frame();
    check("a window covers it", RescueScreen.banner == null && !shade.shown);
    Ui.closeView("menu.main");
    frame();
    check("and it returns after the window", RescueScreen.banner != null);

    FakeGame.dead = false;
    frame();
    check("gone after getting up", RescueScreen.banner == null);
}

function searching() {
    FakeGame.people[1].dead = true;
    FakeGame.focus = 1;
    check("nobody searches the unconscious", !playerInventoryNativeAllowed());
}

finish(function() {
    fire("onInit");
    fakePerson(heroId, "Ja");
    finding();
    lying();
    searching();
});
