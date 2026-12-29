function signs() {
    local window = Ui.opened("player.vitals");
    return window != null ? window.tag : null;
}

function settle() {
    for (local i = 0; i < 60; i++) {
        frame(50);
    }
}

function tired(value, max = 100) {
    CSharpProtocol.handlers[StaminaMessage]({ value = value, maximum = max });
}

function look() {
    tired(100);
    settle();
    local hud = signs();
    check("widac trzy paski", hud != null && hud.bars.len() == 3 && hud.bars[0].back.shown);
    check("zycie po lewej, mana po prawej, kondycja pod nimi", hud.bars[0].back.x < hud.bars[2].back.x && hud.bars[0].back.y == hud.bars[2].back.y && hud.bars[1].back.y > hud.bars[0].back.y);
    check("paski w oknie", hud.badges[0].ground.x == hud.rx && hud.badges[2].ground.x + hud.badges[2].ground.w == hud.rx + hud.rw && hud.bars[1].back.y + hud.bars[1].back.h <= hud.ry + hud.rh);
    check("nie przejmuje sterowania", !Ui.isOpen() && !Fake.controlsOff);
    check("srodek ekranu", abs(hud.rx + hud.rw / 2 - Fake.screen.x / 2) <= 2);
    check("dol ekranu", hud.ry > Fake.screen.y * 3 / 4 && hud.ry + hud.rh < Fake.screen.y);
    check("pelne", hud.levels[0] == 1.0 && hud.levels[1] == 1.0 && hud.levels[2] == 1.0);
    check("liczby", hud.bars[0].number.text == "100 / 100" && hud.bars[1].number == null && hud.bars[2].number.text == "10 / 10");
}

function levels() {
    local hud = signs();
    local bar = hud.bars[1];
    local full = bar.fill.w;
    tired(40);
    frame(50);
    check("ubytek widac jako slad", hud.levels[1] == 0.4 && hud.trails[1] > 0.4 && bar.lost.shown && hud.values[1] == 40);
    settle();
    check("slad znika", hud.trails[1] == 0.4 && !bar.lost.shown);
    check("ucieta tekstura, nie sciesniona", abs(bar.fill.w - full * 0.4) <= 1 && fabs(bar.fill.part[2] - VitalBarPart.w * 0.4) < 0.01);

    tired(0);
    settle();
    check("pusty pasek", !bar.fill.shown && bar.back.shown);
    tired(100);
    frame(50);
    check("rosnie plynnie", bar.fill.w < full && !bar.lost.shown);
    settle();
    check("znowu pelny", bar.fill.w == full);
}

function danger() {
    local hud = signs();
    check("bez alarmu", hud.alarm == 0.0);
    FakeBody.health = 10;
    frame(50);
    local first = hud.alarm;
    frame(200);
    check("malo zdrowia pulsuje", first != hud.alarm && hud.bars[0].rim.parts[0].tint[1] != hud.bars[2].rim.parts[0].tint[1]);
    FakeBody.health = 100;
    settle();
    check("alarm mija", hud.alarm == 0.0);
}

function hiding() {
    local old = signs().weakref();
    tap(KEY_TAB);
    frame();
    check("znika pod oknem", Ui.isOpen() && signs() == null);
    Ui.closeAll();
    frame();
    frame();
    check("wraca", signs() != null && old.ref() == null);
    chatView().start();
    frame();
    check("zostaje przy pisaniu", Ui.isOpen() && signs() != null);
    chatView().stop();
    frame();
    NpcbEditor.visible = true;
    frame();
    check("nie zaslania edytora", signs() == null);
    NpcbEditor.visible = false;
}

finish(function() {
    fire("onInit");
    look();
    levels();
    danger();
    hiding();
});
