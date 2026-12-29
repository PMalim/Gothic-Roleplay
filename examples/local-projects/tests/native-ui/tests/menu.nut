function top() {
    return Ui.activeWindow();
}

function buttonIn(element, text) {
    foreach (child in element.children) {
        if ((child instanceof UiFlatButton || child instanceof UiFlatTab || child instanceof UiButton) && child.text == uiPl(text)) {
            return child;
        }

        local found = buttonIn(child, text);
        if (found != null) {
            return found;
        }
    }

    return null;
}

function clickButton(text) {
    click(buttonIn(top(), text));
}

function isMain() {
    return top() != null && top() == Ui.opened("menu.main");
}

function opening() {
    frame();
    check("menu Gothica wylaczone", FakeGame.disabledKeys[GAME_END] == true);
    check("Esc przejety", tap(KEY_ESCAPE));
    check("Esc otwiera", isMain() && Fake.cursorOn && Fake.controlsOff);
    tap(KEY_ESCAPE);
    check("Esc zamyka", top() == null && !Fake.cursorOn && !Fake.controlsOff);

    Fake.down[KEY_ESCAPE] <- true;
    fire("onKeyDown", KEY_ESCAPE);
    frame();
    fire("onKeyDown", KEY_ESCAPE);
    frame();
    check("trzymany Esc nie miga", isMain());
    delete Fake.down[KEY_ESCAPE];
    fire("onKeyUp", KEY_ESCAPE);
    frame();
    clickButton(tr("Back to the game"));
    check("przycisk wraca", top() == null);
}

function pages() {
    tap(KEY_ESCAPE);
    clickButton(tr("Settings"));
    check("ustawienia", top() == Ui.opened("menu.settings") && Ui.opened("menu.main") == null);

    Fake.down[KEY_ESCAPE] <- true;
    fire("onKeyDown", KEY_ESCAPE);
    fire("onKeyDown", KEY_ESCAPE);
    frame();
    check("Esc cofa o jeden poziom", isMain());
    delete Fake.down[KEY_ESCAPE];
    fire("onKeyUp", KEY_ESCAPE);

    clickButton(tr("Relations"));
    clickButton(tr("Go back"));
    check("Wroc wraca do menu", isMain());
    tap(KEY_ESCAPE);
    check("wszystko zamkniete", top() == null && Ui.opened("menu.main") == null);

    tap(KEY_ESCAPE);
    clickButton(tr("Relations"));
    Ui.closeAll();
    frame();
    check("closeAll nie wraca do menu", top() == null);
}

function settings() {
    tap(KEY_ESCAPE);
    clickButton(tr("Settings"));
    local view = top().tag;
    view.sliders.width.setValue(90);
    view.sliders.text.setValue(130);
    frame();
    check("czat zmienia sie od razu", chatView().window.rw > Fake.screen.x * 85 / 100 && chatView().log.zoom == 1.3);
    clickButton(tr("Reset chat"));
    check("przywrocone", chatSettings().width == 70 && view.sliders.width.value == 70 && view.sliders.text.value == 100);

    view.sliders.sound.setValue(40);
    view.sliders.sight.setValue(150);
    check("glosnosc i widok", fabs(FakeMenu.sound - 0.4) < 0.01 && fabs(FakeMenu.sight - 1.5) < 0.01);
    FakeMenu.sound = 1.0;
    fire("onInit");
    check("glosnosc zapamietana", fabs(FakeMenu.sound - 0.4) < 0.01);

    click(view.shownSwitch);
    check("czat ukryty", !chatIsShown());
    click(view.shownSwitch);
    check("czat pokazany", chatIsShown());

    clickButton("125%");
    frame();
    check("skala", fabs(Ui.userScale - 1.25) < 0.01 && top() == Ui.opened("menu.settings"));
    clickButton("100%");
    frame();
    check("skala wraca", fabs(Ui.userScale - 1.0) < 0.01);
    tap(KEY_ESCAPE);
    tap(KEY_ESCAPE);
}

function rowsOf(view, type) {
    return view.list.children.filter(@(i, child) child instanceof type);
}

function relations() {
    tap(KEY_ESCAPE);
    FakeGame.sent.clear();
    clickButton(tr("Relations"));
    local view = top().tag;
    check("pyta serwer", FakeGame.sent.len() == 1 && "open" in FakeGame.sent[0]);
    fakeRelations();
    frame();
    check("miejsca", rowsOf(view, MenuRelationRow).len() == 4 && view.guildText.text.find("Farmer") != null);
    clickButton(tr("Characters"));
    check("postacie", rowsOf(view, MenuRelationRow).len() == 3);
    clickButton(tr("Players"));
    check("gracze", rowsOf(view, UiRow).len() == 2);
    tap(KEY_ESCAPE);
    tap(KEY_ESCAPE);
    fakeRelations();
    check("spozniona odpowiedz bez okna", top() == null);
}

function stubborn() {
    frame();
    check("menu gry wylaczone i odpiete", FakeGame.disabledKeys[GAME_END] == true && FakeGame.endKeys == null);
    disableLogicalKey(GAME_END, false);
    frame();
    check("blokada wraca sama", FakeGame.disabledKeys[GAME_END] == true);
    fire("onExit");
    check("wyjscie oddaje klawisz", FakeGame.disabledKeys[GAME_END] == false && FakeGame.endKeys[0] == KEY_ESCAPE);
    frame();
    fire("onCommand", "esc", "");
    FakeGame.mob = FakePointer("0000000000000000");
    check("pusty wskaznik to brak obiektu", !playerUsesMob());
    FakeGame.mob = FakePointer("00000000A0");
    check("prawdziwy obiekt", playerUsesMob());
    FakeGame.mob = NoMob;
    Fake.down[KEY_ESCAPE] <- true;
    frame();
    frame();
    check("dziala bez zdarzenia klawisza", isMain());
    fire("onKeyDown", KEY_ESCAPE);
    check("spoznione zdarzenie nie zamyka", isMain());
    delete Fake.down[KEY_ESCAPE];
    fire("onKeyUp", KEY_ESCAPE);
    frame();
    tap(KEY_ESCAPE);
    check("Esc zamyka", top() == null);
}

function loggingOut() {
    lobbyKeepToken("t1");
    tap(KEY_ESCAPE);
    check("nie ma menu Gothica", buttonIn(top(), "Gothic menu") == null);
    FakeGame.sent.clear();
    clickButton(tr("Log out"));
    check("pyta o wylogowanie", FakeGame.sent.len() == 0 && !isMain());
    clickButton(tr("Yes"));
    check("wylogowanie zapomina konto", FakeGame.sent.top().logout == "t1" && lobbyToken() == "");
    fakeLobby();
    frame();
    check("wraca logowanie, bez menu", Lobby.page == "lobby.login" && Ui.opened("menu.main") == null && !lobbyView().waits);
    CSharpProtocol.handlers[WorldEnteredMessage]({ hour = 12, minute = 0 });
    frame();
    check("po wejsciu nic nie zostaje", top() == null);
}

function blocking() {
    FakeGame.mob = FakePointer("0C2");
    fire("onOpenInventory");
    frame();
    check("skrzynia: Esc dla gry", FakeGame.disabledKeys[GAME_END] == false && !tap(KEY_ESCAPE) && top() == null);
    FakeGame.mob = NoMob;
    fire("onCloseInventory");
    frame();
    check("po skrzyni znowu nasze", FakeGame.disabledKeys[GAME_END] == true);

    tap(KEY_T, 't');
    frame(100);
    tap(KEY_ESCAPE);
    check("Esc w czacie tylko zamyka czat", !chatIsTyping() && top() == null);

    foreach (set in [@(on) Fake.console = on, @(on) NpcbEditor.visible = on, @(on) Fake.chatOpen = on]) {
        set(true);
        tap(KEY_ESCAPE);
        check("zablokowane", top() == null);
        set(false);
    }
}

function leaving() {
    tap(KEY_ESCAPE);
    clickButton(tr("Quit game"));
    check("pyta", FakeMenu.exits == 0 && !isMain());
    clickButton(tr("No"));
    check("zostaje", FakeMenu.exits == 0 && isMain());
    clickButton(tr("Quit game"));
    clickButton(tr("Yes"));
    check("wychodzi", FakeMenu.exits == 1);
    tap(KEY_ESCAPE);
}

function memory() {
    fakePerson(0, "Bohater");
    fakePerson(1, "Cwaniak77");
    fakeIdentity(1, "bbbb");
    FakeGame.sent.clear();
    local receive = @(name, relation) CSharpProtocol.handlers[PersonMemoryMessage](PersonMemoryMessage("bbbb", name, relation, ""));

    receive("Bennet", "friend");
    check("imie z serwera", getPlayerName(1) == "Bennet" && FakeGame.sent.len() == 0);
    playersGet(1).remember("Gorn", "rival", "topor");
    check("zmiana idzie na serwer", FakeGame.sent.len() == 1 && FakeGame.sent[0].name == "Gorn" && FakeGame.sent[0].note == "topor");
    receive("", "stranger");
    check("serwer nie zna: klient odsyla", FakeGame.sent.len() == 2 && FakeGame.sent[1].name == "Gorn" && getPlayerName(1) == "Gorn");
    playersGet(1).forget();
    check("zapomnienie idzie na serwer", FakeGame.sent.len() == 3 && FakeGame.sent[2].name == "");
    receive("", "stranger");
    check("obaj nie znaja: cisza", FakeGame.sent.len() == 3);
}

function main() {
    fire("onInit");
    opening();
    pages();
    settings();
    relations();
    stubborn();
    loggingOut();
    blocking();
    leaving();
    memory();
}

finish(main);
