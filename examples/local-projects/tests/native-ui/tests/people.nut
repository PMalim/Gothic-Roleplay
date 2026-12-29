function wait() {
    frame(200);
    frame();
}

function personView() {
    return Ui.opened("player.person").tag;
}

function openPerson(id) {
    meet(id);
    local window = Ui.opened("player.meet");
    if (window != null) {
        click(window.tag.nameButton);
        frame();
    }
}

function meet(id) {
    FakeGame.focus = id;
    tap(KEY_LCONTROL);
    frame();
}

function describing() {
    local before = FakeGame.sent.len();
    meet(1);
    check("Ctrl daje wybor", Ui.opened("player.meet") != null && Ui.opened("player.person") == null);
    click(Ui.opened("player.meet").tag.lookButton);
    check("pyta o opis", FakeGame.sent.len() == before + 1 && FakeGame.sent.top().describe == 1 && !Ui.isOpen());

    CSharpProtocol.handlers[DescriptionMessage]({ player = 1, text = "Rudy i piegowaty." });
    frame();
    check("opis widoczny", Ui.opened("player.description") != null && seen("Rudy i piegowaty."));
    check("dla obcego to nieznajomy", seen(tr("Stranger")) && !seen("Cwaniak77"));
    tap(KEY_ESCAPE);
    check("Esc zamyka opis", !Ui.isOpen());

    CSharpProtocol.handlers[DescriptionMessage]({ player = 1, text = "" });
    frame();
    check("pusty opis", seen(tr("Nothing about this person catches your eye.")));
    tap(KEY_ESCAPE);
    CSharpProtocol.handlers[DescriptionMessage]({ player = 77, text = "Duch" });
    check("kto wyszedl, tego nie widac", !Ui.isOpen());
    FakeGame.sent.pop();
}

function seen(text) {
    foreach (view in visibleViews()) {
        if (view instanceof Label && view.text == uiPl(text)) {
            return true;
        }
    }

    return false;
}

function strangers() {
    fakePerson(0, "Bohater");
    fakeIdentity(0, "aaaa");
    fakeIdentity(1, "bbbb");
    fakePerson(1, "Cwaniak77");
    fakePerson(2, "Drugi", false);
    fakePerson(20, "Vino");

    check("bohater ma swoj nick", playersHero().name() == "Bohater" && getPlayerName(0) == "Bohater");
    check("bohater jest bohaterem", playersHero() instanceof PlayerHero);
    check("cechy bohatera", playersHero().strength() == 160);
    check("obcy jest nieznajomym", getPlayerName(1) == tr("Stranger"));
    check("prawdziwy nick zostaje w strukturze", playersGet(1).nick == "Cwaniak77");
    check("klucz przed utworzeniem gracza", playersGet(1).key == "bbbb");
    check("NPC zostaje w spokoju", playersGet(20) == null && getPlayerName(20) == "Vino");
    check("inni i bliscy", playersOthers().len() == 2 && playersNear().len() == 1);
    check("po kluczu", playersByKey("bbbb") == playersGet(1) && playersByKey("") == null);
    check("odleglosc", fabs(playersHero().distanceTo(playersGet(1)) - 100.0) < 0.1);
}

function hint() {
    FakeGame.focus = 1;
    lookAt(1, tr("Stranger"), 4000, 3000);
    check("nieznajomy: samo imie, bez podpowiedzi", Focus.plate != null && Focus.plate.shown() && !Focus.plate.hint.shown);
    frame(200);
    check("tabliczka znika", !Focus.plate.shown());
    lookAt(20, "Vino", 4000, 3000);
    lookAt(null, "Skrzynia", 4000, 3000);
    check("bez podpowiedzi przy NPC i rzeczach", !Focus.plate.hint.shown && Focus.plate.title.text == "Skrzynia");
}

function naming() {
    openPerson(20);
    check("NPC: rozmowa zamiast okna", Ui.opened("player.person") == null && FakeGame.sent.len() == 1);

    FakeGame.weapon = 1;
    openPerson(20);
    check("z bronia w rece Ctrl tylko bije", FakeGame.sent.len() == 1);
    FakeGame.weapon = 0;
    FakeGame.mob = FakePointer("0B3");
    openPerson(20);
    FakeGame.mob = NoMob;
    check("przy obiekcie Ctrl go uzywa", FakeGame.sent.len() == 1);
    openPerson(null);
    check("bez nikogo cisza", FakeGame.sent.len() == 1);
    FakeGame.focus = 20;
    fire("onKeyDown", KEY_LCONTROL);
    fire("onKeyDown", KEY_LCONTROL);
    fire("onKeyUp", KEY_LCONTROL);
    check("trzymany Ctrl pyta raz", FakeGame.sent.len() == 2);
    FakeGame.sent.pop();

    openPerson(2);
    check("bez klucza nie da sie nazwac", Ui.opened("player.person") == null);
    fakeIdentity(2, "cccc");

    openPerson(1);
    check("Ctrl otwiera okno", Ui.opened("player.person") != null);
    check("gracz: bez rozmowy z NPC", FakeGame.sent.len() == 1);
    check("nic nie wpada w pole", personView().nameInput.text == "");
    check("mozna od razu pisac", Ui.focus == personView().nameInput);

    type("Lukasz");
    personView().nameInput.setText(uiPl("  Łukasz 100% z Khorinis "));
    click(personView().relationButtons[2]);
    check("wybrana relacja", personView().relationButtons[2].active);
    personView().noteInput.setText(uiPl("Winien 50 sztuk złota"));
    personView().save();
    frame();

    local wanted = uiPl("Łukasz 100% z Khorinis");
    check("okno zamkniete", Ui.opened("player.person") == null);
    check("imie w grze", getPlayerName(1) == wanted);
    check("relacja", playersGet(1).relation().id == "friend");
    check("kolor relacji", FakeGame.people[1].color[0] == 130);

    lookAt(1, wanted, 4000, 3000);
    check("pod imieniem mala relacja", Focus.plate.hint.text == "Przyjaciel" && Focus.plate.hint.scale < Focus.plate.title.scale * 0.7);

    local saved = LocalStorage.data["player.known.bbbb"];
    local plain = true;
    foreach (field in ["name", "note"]) {
        foreach (char in saved[field]) {
            plain = plain && (char & 0xFF) < 127 && (char & 0xFF) >= 32;
        }
    }

    check("zapis tylko w ASCII", plain);
}

function returning() {
    fakeLeave(1);
    check("po wyjsciu znika", playersGet(1) == null);
    PlayerMemory.records.clear();

    fakePerson(3, "Cwaniak77");
    check("bez klucza jeszcze obcy", getPlayerName(3) == tr("Stranger"));
    fakeIdentity(3, "bbbb");
    check("poznany pod innym id", getPlayerName(3) == uiPl("Łukasz 100% z Khorinis"));
    check("notatka wraca", playersGet(3).note() == uiPl("Winien 50 sztuk złota"));

    fire("onPlayerChangeNickname", 3, "NowyNick");
    check("zmiana nicku nie odslania", getPlayerName(3) == uiPl("Łukasz 100% z Khorinis"));
    check("nowy nick w strukturze", playersGet(3).nick == "NowyNick");

    FakeGame.people[3].name = "NowyNick";
    fire("onPlayerSpawn", 3);
    check("imie wraca po odrodzeniu", getPlayerName(3) == uiPl("Łukasz 100% z Khorinis"));
}

function forgetting() {
    openPerson(3);
    check("okno pokazuje zapisane", personView().nameInput.text == uiPl("Łukasz 100% z Khorinis"));
    click(personView().forgetButton);
    check("zapomniany", getPlayerName(3) == tr("Stranger") && FakeGame.people[3].color[0] == 255);
    check("zapis usuniety", !("player.known.bbbb" in LocalStorage.data));

    openPerson(3);
    personView().save();
    check("pusty wpis sie nie zapisuje", !("player.known.bbbb" in LocalStorage.data));

    LocalStorage.data["player.known.cccc"] <- { name = 5, relation = "nic" };
    PlayerMemory.records.clear();
    check("uszkodzony wpis", !playersGet(2).known() && playersGet(2).relation().id == "stranger");
}

function leavingWhileOpen() {
    openPerson(3);
    local view = personView();
    view.nameInput.setText("Dawny");
    fakeLeave(3);
    fakePerson(3, "KtosInny");
    view.save();
    check("nowy gracz nie dostaje cudzego imienia", getPlayerName(3) == tr("Stranger"));
    check("imie zapisane dla wlasciwej osoby", playerMemoryOf("bbbb").name == "Dawny");
}

function blockedAndMemory() {
    foreach (block in [
        @(on) Fake.chatOpen = on,
        @(on) FakeGame.dead = on,
        @(on) NpcbEditor.visible = on,
        @(on) NpcbCam.on = on,
    ]) {
        block(true);
        openPerson(2);
        check("zablokowane otwieranie", Ui.opened("player.person") == null);
        block(false);
    }

    openPerson(2);
    local window = Ui.opened("player.person").weakref();
    local model = personView().weakref();
    tap(KEY_ESCAPE);
    tap(KEY_ESCAPE);
    frame(6000);
    frame();
    check("okno i model zwolnione", window.ref() == null && model.ref() == null);
}

function business() {
    fakePerson(1, "Cwaniak77");
    meet(1);
    local before = FakeGame.sent.len();
    check("handel dla kazdego, straz tylko na sluzbie", Ui.opened("player.meet").tag.tradeButton.shown && !Ui.opened("player.meet").tag.dutyButton.visible);
    click(Ui.opened("player.meet").tag.tradeButton);
    check("handel pyta druga osobe", FakeGame.sent.top().exchangeAsk == 1 && !Ui.isOpen());
    FakeGame.sent.pop();
    PlayerLife.isOnDuty = true;
    meet(1);
    frame();
    click(Ui.opened("player.meet").tag.dutyButton);
    PlayerLife.isOnDuty = false;
    check("interesy otwiera serwer", FakeGame.sent.len() == before + 1 && FakeGame.sent.top().meet == 1 && !Ui.isOpen());
    FakeGame.sent.pop();
}

finish(function() {
    fire("onInit");
    strangers();
    hint();
    business();
    describing();
    naming();
    returning();
    forgetting();
    leavingWhileOpen();
    blockedAndMemory();
});
