function find(element, text) {
    foreach (child in element.children) {
        if (child instanceof UiFlatButton && child.text == text) {
            return child;
        }

        local found = find(child, text);
        if (found != null) {
            return found;
        }
    }

    return null;
}

function push(text) {
    frame();
    click(find(Ui.activeWindow(), uiPl(text)));
}

function sent() {
    return FakeGame.sent.len() > 0 ? FakeGame.sent.top() : null;
}

function loggingIn() {
    FakeClock.hour = 23;
    fakeLobby();
    frame();
    frame();
    check("logowanie widoczne", Lobby.page == "lobby.login" && lobbyIsOpen() && Fake.cursorOn);
    check("postac ukryta, kamera zajeta", FakeStage.alpha == 0.0 && FakeStage.frozen && !Camera.movementEnabled);
    check("napisy laczenia zniknely", Fake.joinMessages == 0);
    check("dzien na scenie", FakeClock.hour == 13);
    check("Esc nie zamyka", tap(KEY_ESCAPE) != null && Lobby.page == "lobby.login" && Ui.isOpen());

    local view = lobbyView();
    FakeGame.sent.clear();
    Ui.setFocus(view.password);
    tap(KEY_RETURN);
    check("pusty login nie wychodzi", sent() == null && view.problem.visible);
    view.login.setText("Edgar");
    view.password.setText("tajne-haslo");
    view.submit();
    local first = sent();
    check("logowanie wyslane", first.kind == 0 && first.login == "Edgar");
    check("haslo nie wychodzi z gry", first.proof.len() == 64 && first.proof.find("tajne") == null);
    check("skrot bez wzgledu na wielkosc liter loginu", first.proof == lobbyProof("EDGAR", "tajne-haslo"));
    view.submit();
    check("drugi raz dopiero po odpowiedzi", FakeGame.sent.len() == 1);
    CSharpProtocol.handlers[AccountReplyMessage]({ error = uiPl("Zły login albo hasło."), code = "" });
    check("blad na oknie", view.problem.visible && !view.waits);
    check("login zapamietany, haslo nie", lobbyRememberedLogin() == "Edgar" && uiStored("lobby.password") == null);
}

function flying() {
    local before = Camera.position;
    local turned = 0.0;
    local jump = 0.0;
    local lowest = 100000.0;
    local yaw = Camera.rotation.y;
    local round = LobbyFlightPath.len() * LobbyFlightStep / LobbyFlight.speed;
    for (local i = 0; i < (round * 4).tointeger() + 8; i++) {
        frame(250);
        local now = Camera.position;
        local dx = now.x - before.x;
        local dy = now.y - before.y;
        local dz = now.z - before.z;
        jump = uiMax(jump, sqrt(dx * dx + dy * dy + dz * dz));
        local by = fabs(Camera.rotation.y - yaw);
        turned = uiMax(turned, uiMin(by, 360.0 - by));
        lowest = uiMin(lowest, now.y);
        before = now;
        yaw = Camera.rotation.y;
    }

    check("kamera leci plynnie cale okrazenie", jump > 200.0 && jump < 340.0);
    check("obraca sie lagodnie", turned < 6.0);
    check("wysoko nad ziemia", lowest > 1900.0);
    check("okno zostaje", Lobby.page == "lobby.login" && Ui.isOpen());
}

function remembering() {
    local view = lobbyView();
    check("domyslnie nie pamieta", !view.remember.checked && !FakeGame.sent.top().remember);
    view.remember.setChecked(true);
    view.submit();
    check("prosi o zapamietanie", sent().kind == 0 && sent().remember);
    CSharpProtocol.handlers[AccountTokenMessage]({ token = "t1" });
    fakeCharacters();
    check("token zapisany, haslo nie", lobbyToken() == "t1" && uiStored("lobby.password") == null);

    FakeGame.sent.clear();
    fakeLobby();
    check("loguje od razu", FakeGame.sent.len() == 1 && sent().kind == 3 && sent().proof == "t1" && sent().login == "Edgar" && lobbyView().waits);
    CSharpProtocol.handlers[AccountReplyMessage]({ error = "zajete", code = "" });
    lobbyView().submit();
    check("ponowna proba bez hasla", FakeGame.sent.len() == 2 && sent().kind == 3);

    CSharpProtocol.handlers[AccountTokenMessage]({ token = "" });
    CSharpProtocol.handlers[AccountReplyMessage]({ error = "niewazne", code = "" });
    lobbyView().submit();
    check("po uniewaznieniu trzeba hasla", FakeGame.sent.len() == 2 && lobbyView().problem.visible);

    lobbyKeepToken("t2");
    lobbyView().login.setText("Inny");
    lobbyView().submit();
    check("token tylko do swojego konta", FakeGame.sent.len() == 2);
    lobbyLogOut();
    check("wylogowanie zapomina", sent().logout == "t2" && lobbyToken() == "");
    fakeLobby();
    check("potem nie loguje samo", FakeGame.sent.len() == 3 && !lobbyView().waits && lobbyView().remember.checked);
}

function registering() {
    push(tr("Create account"));
    local view = lobbyView();
    check("lot trwa przy rejestracji", LobbyCamera.shot == "view");
    check("formularz konta", view.kind == "register" && view.repeated != null);
    view.password.setText("krotkie");
    view.repeated.setText("krotkie");
    FakeGame.sent.clear();
    view.submit();
    check("krotkie haslo", sent() == null);
    view.password.setText("dlugie-haslo");
    view.repeated.setText("inne-haslo-x");
    view.submit();
    check("rozne hasla", sent() == null);
    view.repeated.setText("dlugie-haslo");
    view.submit();
    check("rejestracja wyslana", sent().kind == 1);

    CSharpProtocol.handlers[AccountReplyMessage]({ error = "", code = "ABCD-EFGH-JKMN-PQRS" });
    fakeCharacters(0);
    frame();
    check("kod zostaje na ekranie", Lobby.page == "lobby.code" && lobbyView().code == "ABCD-EFGH-JKMN-PQRS");
    push(tr("Saved it, next"));
    check("bez postaci od razu kreator", Lobby.page == "lobby.creator");
}

function creating() {
    local view = lobbyView();
    frame();
    check("postac widoczna", FakeStage.alpha == 1.0 && FakeStage.visual[0] == "HUM_BODY_NAKED0");
    view.draft.name = "Edgar";
    FakeGame.sent.clear();
    view.next();
    check("imie najpierw sprawdza serwer", sent().onlyCheck && sent().name == "Edgar" && view.step == 0);
    view.next();
    check("nie pyta dwa razy", FakeGame.sent.len() == 1);
    CSharpProtocol.handlers[CharacterReplyMessage]({ error = uiPl("To imię jest zajęte.") });
    check("zajete imie zostaje na kroku", view.step == 0 && view.problem.visible);
    view.next();
    CSharpProtocol.handlers[CharacterReplyMessage]({ error = "" });
    check("wolne imie idzie dalej", view.step == 1);

    view.draft.look.height = 108;
    view.show();
    check("wzrost od razu widac", FakeStage.scale > 1.07);
    push(tr("Stocky"));
    check("budowa z przycisku", view.draft.look.build == 60 && FakeStage.fatness > 0.59);

    view.next();
    view.draft.chooseSkin(0);
    view.draft.chooseSkin(1);
    view.refresh();
    check("karnacja zmienia twarz", view.draft.look.face == 58 && FakeStage.visual[1] == 1);
    view.next();
    check("twarz z bliska", view.step == 3 && LobbyCamera.shot == "face");
    frame();
    local heads = view.panel.children.filter(@(i, part) part instanceof UiGrid)[0].children;
    check("szesc glow z ta sama twarza", heads.len() == 6 && heads[0].file == "NPCB_HEAD_BALD_" + view.draft.look.face + ".TGA");
    click(heads[3]);
    frame();
    check("wybrana glowa", view.draft.look.head == "HUM_HEAD_PONY" && FakeStage.visual[2] == "HUM_HEAD_PONY");
    local faces = view.panel.children.filter(@(i, part) part instanceof UiGrid)[1].children;
    check("twarze na wybranej glowie", faces[1].file == "NPCB_HEAD_PONY_" + lobbyTone(view.draft.look).faces[1] + ".TGA");
    click(faces[1]);
    check("wybrana twarz", view.draft.look.face == lobbyTone(view.draft.look).faces[1] && FakeStage.visual[3] == view.draft.look.face);
    frame();
    local pages = view.page;
    view.page = 3;
    view.refresh();
    frame();
    check("ostatnia strona twarzy", view.page == 3 && pages == 0);

    view.go(0);
    view.draft.chooseSex(true);
    view.refresh();
    check("kobieta", FakeStage.visual[0] == "HUM_BODY_BABE0" && FakeStage.overlays.len() == 1 && view.draft.look.height == 108);
    check("glowa kobiety", LobbyLooks.heads[1].find(view.draft.look.head) != null);
    view.go(3);
    FakeGame.sent.clear();
    view.next();
    check("postac wyslana", !sent().onlyCheck && sent().look.female && sent().look.height == 108);

    standing();

    local turn = LobbyCamera.turn;
    local screen = Ui.activeWindow();
    press(screen.rx + screen.rw - 60, 500);
    moveTo(screen.rx + screen.rw - 260, 500);
    release();
    check("obrot mysza", LobbyCamera.turn != turn);
}

function standing() {
    lobbyStageShow(LobbyStage.look, "body");
    for (local i = 0; i < 60; i++) {
        frame();
    }

    local camera = Camera.position;
    FakeStage.at = { x = LobbyPlace.x + 40.0, y = LobbyPlace.floor - 300.0, z = LobbyPlace.z };
    frame();
    local held = FakeStage.at;
    check("postac wraca na miejsce", held.x == LobbyPlace.x && held.z == LobbyPlace.z && fabs(held.y - LobbyPlace.floor - 108.0) < 0.01);
    check("kamera ani drgnie", fabs(Camera.position.x - camera.x) < 0.1 && fabs(Camera.position.y - camera.y) < 0.1 && fabs(Camera.position.z - camera.z) < 0.1);
    check("kamera przed postacia", fabs(Camera.rotation.y - (LobbyPlace.angle - 180.0)) < 0.01 && camera.z > LobbyPlace.z + 200.0);
}

function choosing() {
    lobbyView().draft.name = uiPl("Dawny Żuraw");
    fakeCharacters();
    check("nowa postac od razu wybrana", Lobby.chosen == 1);
    lobbyView().choose(0);
    frame();
    check("lista postaci", Lobby.page == "lobby.characters" && lobbyView().rows.len() == 2);
    check("wybrana widoczna", FakeStage.visual[3] == 75);
    lobbyView().choose(1);
    check("bez wygladu niewidoczna", FakeStage.alpha == 0.0);
    lobbyView().enter();
    check("dawna postac do kreatora", Lobby.page == "lobby.creator" && lobbyView().draft.key == "k2");
    lobbyView().next();
    check("jej imienia nie sprawdza", lobbyView().step == 1);
    lobbyView().go(0);
    lobbyView().previous();
    check("anulowanie wraca", Lobby.page == "lobby.characters");

    lobbyView().choose(0);
    FakeGame.sent.clear();
    push(tr("Play"));
    check("wejscie wyslane", sent().choose == "k1");
    CSharpProtocol.handlers[CharacterReplyMessage]({ error = "zajete" });
    FakeStage.at = { x = 0.0, y = 0.0, z = 0.0 };
    frame();
    check("po odmowie znow na miejscu", FakeStage.at.x == LobbyPlace.x);
    push(tr("Play"));
    FakeStage.at = { x = 0.0, y = 0.0, z = 0.0 };
    frame();
    check("po Graj miejsce ustala serwer", FakeStage.at.x == 0.0);
    Ui.closeAll();
    frame(1100);
    check("zamkniete okno wraca", Ui.isOpen() && Lobby.page == "lobby.characters");
}

function entering() {
    CSharpProtocol.handlers[WorldEnteredMessage]({ hour = 21, minute = 40 });
    frame();
    check("okna zamkniete", !lobbyIsOpen() && !Ui.isOpen() && !Fake.cursorOn);
    check("kamera i sterowanie oddane", Camera.movementEnabled && Camera.modeChangeEnabled && !FakeStage.frozen && FakeStage.alpha == 1.0);
    check("godzina serwera", FakeClock.hour == 21 && FakeClock.min == 40);
    check("czat wraca", chatIsShown());
    local at = Camera.position;
    frame();
    check("scena juz nie rusza kamery", Camera.position == at);
}

function main() {
    FakeStage.at <- { x = 0.0, y = 100.0, z = 0.0 };
    getroottable().getPlayerPosition <- @(id) FakeStage.at;
    getroottable().setPlayerPosition <- @(id, x, y, z) FakeStage.at = { x = x, y = y, z = z };
    fire("onInit");
    loggingIn();
    flying();
    remembering();
    registering();
    creating();
    choosing();
    entering();
}

finish(main);
