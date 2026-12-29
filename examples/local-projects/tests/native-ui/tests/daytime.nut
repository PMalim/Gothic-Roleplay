function at(hour, min) {
    FakeClock.hour = hour;
    FakeClock.min = min;
    frame(300);
    frame();
    return Ui.opened("player.daytime").tag;
}

function near(a, b, room = 0.02) {
    return fabs(a - b) <= room;
}

function sky() {
    local noon = daytimeSky(13.0);
    check("poludnie: slonce najwyzej", near(noon.sun.height, 1.0) && near(noon.sun.across, 0.0) && noon.moon.strength == 0 && noon.stars == 0);
    local dawn = daytimeSky(6.0);
    check("swit: slonce po lewej", near(dawn.sun.across, -1.0) && near(dawn.sun.height, 0.0) && dawn.glow > 0.8);
    local dusk = daytimeSky(20.0);
    check("zmierzch: slonce po prawej", near(dusk.sun.across, 1.0) && near(dusk.sun.height, 0.0) && dusk.glow > 0.8);
    local night = daytimeSky(1.0);
    check("noc: ksiezyc i gwiazdy", near(night.moon.height, 1.0) && night.sun.strength == 0 && night.stars == 1.0);

    local whole = true;
    local before = daytimeSky(0.0);
    for (local minute = 1; minute < 1440; minute++) {
        local now = daytimeSky(minute / 60.0);
        foreach (body in ["sun", "moon"]) {
            whole = whole && fabs(now[body].strength - before[body].strength) < 0.05;
        }

        whole = whole && abs(now.sky[0] - before.sky[0]) < 4 && fabs(now.glow - before.glow) < 0.05;
        before = now;
    }

    check("doba bez skokow", whole);
    check("polnoc bez skoku", near(daytimeSky(23.99).moon.across, daytimeSky(0.0).moon.across));
}

function dial() {
    local day = at(13, 0);
    check("dzien: slonce", day.sun.shown && !day.moon.shown);
    check("nie przejmuje sterowania", !Ui.isOpen() && !Fake.controlsOff);
    local height = day.sun.y;
    local evening = at(19, 0);
    check("wieczorem nizej i w prawo", evening.sun.y > height && evening.sun.x > evening.rx + evening.rw / 2);
    local night = at(23, 30);
    check("noca ksiezyc", night.moon.shown && !night.sun.shown);
    check("rozmiar: " + night.rw, night.rw == uiPx(DaytimeSize) && night.rh == night.rw);
    check("lewy dol ekranu", night.rx < Fake.screen.x / 10 && night.ry > Fake.screen.y * 3 / 4);
}

function hiding() {
    local old = Ui.opened("player.daytime").weakref();
    tap(KEY_TAB);
    frame(300);
    check("znika pod oknem", Ui.isOpen() && Ui.opened("player.daytime") == null);
    Ui.closeAll();
    frame(300);
    check("wraca", Ui.opened("player.daytime") != null && old.ref() == null);
    NpcbEditor.visible = true;
    frame(300);
    check("nie zaslania edytora", Ui.opened("player.daytime") == null);
    NpcbEditor.visible = false;
}

finish(function() {
    fire("onInit");
    sky();
    dial();
    hiding();
});
