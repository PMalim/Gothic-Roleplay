look <- lookAt;

finish(function() {
    fire("onInit");
    fakePerson(heroId, "Ja");
    fakePerson(1, "Obcy");
    foreach (bar in [HUD_HEALTH_BAR, HUD_MANA_BAR, HUD_SWIM_BAR, HUD_FOCUS_BAR]) {
        check("pasek z gry ukryty: " + bar, FakeHud[bar] == HUD_MODE_HIDDEN);
    }


    check("napis z gry zastapiony", look(184, "Lobart (184)"));
    local plate = Focus.plate;
    check("bez numeru", plate.title.text == "Lobart" && plate.shadow.text == "Lobart");
    check("cudzy numer zostaje", focusPlainName(5, "Straznik (184)") == "Straznik (184)" && focusPlainName(5, " (5)") == " (5)");
    check("bez broni bez zycia", !plate.back.shown && !plate.fill.shown);
    local nameY = plate.title.y;

    FakeGame.weapon = 1;
    FakeBody.health = 80;
    look(184, "Lobart (184)");
    check("z bronia widac zycie", plate.back.shown && plate.fill.shown && plate.back.file == "BAR_BACK.TGA" && plate.fill.file == "BAR_HEALTH.TGA");
    check("pasek nie zaslania imienia", plate.title.y < nameY && plate.back.y > plate.title.y);
    local full = plate.back.w;
    check("80 procent: " + plate.fill.w + "/" + full, abs(plate.fill.w * 100 / full - 74) <= 2);

    FakeBody.health = 30;
    Fake.now += 50;
    look(184, "Lobart (184)");
    check("strata schodzi powoli", plate.lost.shown && plate.lost.x == plate.fill.x + plate.fill.w);
    for (local i = 0; i < 40; i++) {
        Fake.now += 50;
        look(184, "Lobart (184)");
    }
    check("strata dogania", !plate.lost.shown);
    look(185, "Vino (185)");
    check("nowy cel bez starej straty", !plate.lost.shown);
    look(null, "Skrzynia");
    check("rzecz nie ma zycia", !plate.back.shown && plate.title.text == "Skrzynia");
    FakeGame.weapon = 0;
    look(184, "Lobart (184)");
    check("schowana bron chowa pasek", !plate.back.shown);

    local small = plate.title.scale;
    gameSettingSet("names", 150);
    look(184, "Lobart (184)");
    check("wielkosc z ustawien", fabs(plate.title.scale / small - 1.5) < 0.01);
    gameSettingSet("names", 100);
    local width = uiTextWidth("Lobart", UiTheme.font);
    Fake.screen = { x = 3840, y = 2160, bpp = 32 };
    fire("onChangeResolution");
    look(184, "Lobart (184)");
    check("rosnie z ekranem", uiTextWidth("Lobart", UiTheme.font) > width * 1.5);
    check("srodek nad postacia", abs(plate.title.x + uiTextWidth("Lobart", UiTheme.font, 1.1) / 2 - 1920) <= 2);

    FakeGame.people[190] <- { name = "Wilk", color = [255, 255, 255], near = true, position = { x = 500.0, y = 20.0, z = 700.0 } };
    look(190, "Wilk (190)");
    local point = Focus.anchor.projector.position;
    check("punkt nad glowa", point.x == 500.0 && point.z == 700.0 && point.y == 85.0 + FocusAnchorAbove);
    FakeGame.people[190].position = { x = 540.0, y = 20.0, z = 700.0 };
    frame(16);
    check("idzie za postacia", point.x == 540.0);
    local before = plate.title.x;
    FakeProjector.last.onUpdate({ x = 1000.0, y = 900.0 }, 300.0);
    check("kamera rusza napis bez zdarzenia fokusa", plate.title.x != before && plate.shown());
    FakeProjector.last.onVisibilityChange(false);
    frame(16);
    check("za kamera znika", !plate.shown());
    look(null, "Skrzynia");
    check("punkt nad rzecza", point.x == 120.0 && point.z == 220.0 && point.y == 60.0 + FocusAnchorAbove);
    delete FakeGame.people[190];

    frame(200);
    FakeProjector.last.onUpdate({ x = 1000.0, y = 900.0 }, 300.0);
    check("znika bez celu", !plate.shown() && !plate.back.shown);
    look(184, "Lobart (184)");
    tap(KEY_TAB);
    check("okno: ani nasz, ani z gry", look(184, "Lobart (184)") && !plate.shown());
});
