function sent() {
    return FakeGame.sent.len() > 0 ? FakeGame.sent.top() : null;
}

function begin() {
    fakeLobby();
    fakeCharacters(1);
    frame();
    frame();
    FakeGame.sent.clear();
    fakePrologue();
}

function gap(a, b) {
    local dx = a.x - b.x;
    local dz = a.z - b.z;
    return sqrt(dx * dx + dz * dz);
}

function runTo(time) {
    while (Prologue.story.time < time) {
        frame(20);
    }
}

function untilAsked(question) {
    for (local i = 0; i < 3000; i++) {
        if (Prologue.talk != null && Prologue.talk.asking == question) {
            return true;
        }
        frame(50);
    }
    return false;
}

function leftovers() {
    return FakeScene.actors.len() - 1 + FakeScene.things.len();
}

function scene() {
    begin();
    check("scena trwa, strona lobby zamknieta", Prologue.active && Lobby.page == "" && lobbyIsOpen());
    check("zaczyna w ciemnosci", prologueScreen().isBlack());
    check("kursor schowany, sterowanie zablokowane", (frame(), !Fake.cursorOn && Fake.controlsOff));
    check("bohater na wzgorzu", gap(getPlayerPosition(heroId), PrologueHeroAt) < 1.0);
    check("trzy wilkolaki i dwa konie", Prologue.cast.wolves.len() == 3 && FakeScene.things.len() == 9);

    runTo(2500);
    check("rozjasnia sie", prologueScreen().darkness == 0.0);
    check("pora dnia", FakeClock.hour == PrologueHour);
    check("wilki jedza", FakeScene.actors[Prologue.cast.wolves[0].id].ani == "T_EAT");
    check("paladyni czekaja z dala", Prologue.cast.riders[0].speed == 0.0);

    runTo(16500);
    local captain = Prologue.cast.riders[0];
    local spot = getPlayerPosition(captain.man.id);
    check("szarza przez most w ujeciu mostu", spot.z < -16500.0 && spot.z > -18700.0);
    foreach (i, rider in Prologue.cast.riders) {
        local actor = FakeScene.actors[rider.man.id];
        check("dwureczny miecz w rece jezdzca " + i, actor.hand != null && actor.hand.instance == "ITMW_2H_PAL_SWORD" && actor.belt == null && actor.mode == WEAPONMODE_2HS);
    }
    FakeScene.actors[Prologue.cast.riders[2].man.id].hand = null;
    FakeScene.actors[Prologue.cast.riders[2].man.id].belt = Item("ITMW_2H_PAL_SWORD");
    runTo(17000);
    check("zgubiony miecz wraca do reki", FakeScene.actors[Prologue.cast.riders[2].man.id].hand != null);
    check("galop z mieczem", FakeScene.actors[captain.man.id].ani == "S_2HRUNL" && FakeScene.actors[captain.horse.id].ani == "S_MOUNT_FAST");

    local deaths = [];
    local jump = 0.0;
    local before = getPlayerPosition(captain.man.id);
    while (Prologue.story.time < 26000) {
        frame(20);
        local now = getPlayerPosition(captain.man.id);
        jump = uiMax(jump, gap(now, before));
        before = now;
        foreach (i, wolf in Prologue.cast.wolves) {
            if (wolf.dead && deaths.find(i) == null) {
                deaths.append(i);
                print("NUI  wilk " + i + " ginie w " + Prologue.story.time + ", jezdziec o " + gap(getPlayerPosition(wolf.id), getPlayerPosition(Prologue.cast.riders[i].man.id)).tointeger() + " cm");
            }
        }
        if (deaths.len() == 3 && !("allDead" in getroottable())) {
            ::allDead <- Prologue.story.time;
        }
    }
    check("wszystkie wilki gina w ujeciu szarzy", deaths.len() == 3 && allDead > 18600 && allDead < 22200);
    check("kon plynie bez skokow", jump < 40.0);
    foreach (i, wolf in Prologue.cast.wolves) {
        check("cios blisko wilka " + i, FakeScene.actors[Prologue.cast.riders[i].man.id].played.find("T_2HATTACKMOVE") != null);
    }
    check("jezdzcy stoja", Prologue.cast.riders[1].speed == 0.0 && Prologue.cast.riders[2].speed == 0.0);

    while (!Prologue.story.ended && Prologue.story.time < 60000) {
        frame(20);
    }
    print("NUI  kapitan dojezdza w " + Prologue.story.time);
    local meeting = gap(getPlayerPosition(captain.man.id), PrologueHeroAt);
    foreach (i, rider in Prologue.cast.riders) {
        local actor = FakeScene.actors[rider.man.id];
        check("miecz na plecach w rozmowie " + i, actor.hand == null && actor.belt != null && actor.mode == WEAPONMODE_NONE);
    }
    check("kapitan przy bohaterze", captain.isThere() && meeting > 200.0 && meeting < 500.0 && Prologue.story.time < 36000);
}

function talking() {
    check("pyta skad", untilAsked("home"));
    frame();
    local screen = prologueScreen();
    check("kursor przy pytaniu", Fake.cursorOn && screen.choices.visible && screen.note.visible);
    tap(KEY_DOWN);
    check("opis zmienia sie z odpowiedzia", screen.note.text.find("Khorinis") != null);
    tap(KEY_DOWN);
    check("bez opisu pudelko znika", !screen.note.visible);
    tap(KEY_9);
    check("numer spoza listy nic nie robi", Prologue.talk.asking == "home");
    tap(KEY_2);
    check("odpowiedz przyjeta", Prologue.talk.home == 1 && !screen.choices.visible);
    frame();
    check("kursor znika", !Fake.cursorOn);
    check("pyta kim jestes", untilAsked("calling") && sent() == null);
    frame();
    local choices = screen.choices;
    clickAt(choices.rx + uiPx(60), choices.ry + uiPx(10) + uiPx(12));
    check("klik wybiera", Prologue.talk.calling == 0);
    for (local i = 0; i < 1000 && sent() == null; i++) {
        frame(50);
    }
    check("odpowiedzi ida w ciemnosci", sent() != null && sent().home == 1 && sent().calling == 0 && screen.isBlack());
    frame(50);
    check("tylko raz", FakeGame.sent.len() == 1);

    CSharpProtocol.handlers[WorldEnteredMessage]({ hour = 9, minute = 5 });
    frame();
    check("po scenie nic nie zostaje", leftovers() == 0 && !Prologue.active && Ui.opened("prologue") == null);
    check("dzwieki ucichly", FakeScene.sounds.filter(@(i, sound) sound.on).len() == 0);
    check("gracz odzyskuje gre", !FakeStage.frozen && Camera.movementEnabled && !Fake.controlsOff && !lobbyIsOpen() && FakeClock.hour == 9);
}

function skipping() {
    begin();
    runTo(4000);
    tap(KEY_SPACE);
    check("spacja pomija", Prologue.story.ended && Prologue.cast.wolves[0].dead && Prologue.cast.riders[0].isThere());
    check("rozmowa po pominieciu", untilAsked("home"));
    fakeLobby();
    frame();
    check("zerwana scena wraca do logowania", !Prologue.active && leftovers() == 0 && Lobby.page == "lobby.login");
    CSharpProtocol.handlers[WorldEnteredMessage]({ hour = 9, minute = 5 });
}

function broken() {
    FakeScene.breaks = true;
    FakeScene.next = -1;
    begin();
    check("bez sceny nic nie zostaje", Prologue.story == null && leftovers() == 0);
    check("a rozmowa i tak jest", untilAsked("home") && !prologueScreen().isBlack());
    CSharpProtocol.handlers[WorldEnteredMessage]({ hour = 9, minute = 5 });
}

function main() {
    scene();
    talking();
    skipping();
    broken();
}

finish(main);
