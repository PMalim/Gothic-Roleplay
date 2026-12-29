function view() {
    local window = Ui.opened("player.missions");
    return window != null ? window.tag : null;
}

function buttons(parent) {
    return parent.children.filter(@(i, child) child instanceof UiFlatButton);
}

function labels() {
    return visibleViews().filter(@(i, view) view instanceof Label).map(@(view) view.text);
}

function shows(text) {
    foreach (label in labels()) {
        if (label.find(uiPl(text)) != null) {
            return true;
        }
    }

    return false;
}

function opening() {
    check("dziennik gry wylaczony", FakeGame.disabledKeys[GAME_SCREEN_LOG] == true);
    tap(KEY_L, 'l');
    check("L otwiera", view() != null && Ui.isOpen());
    check("pyta serwer", FakeGame.sent.len() == 1 && FakeGame.sent[0].journal);
    check("czeka", shows("Czekam na serwer"));

    CSharpProtocol.handlers[MissionsMessage]({ ids = [], titles = [], givers = [], texts = [], goals = [], rewards = [], done = [] });
    frame();
    check("pusty dziennik podpowiada", shows("Nie masz"));
}

function reading() {
    fakeMissions();
    frame();
    check("pierwsza misja wybrana", view().chosen == "MIS_LOBART_TURNIPS" && shows("Zleca: Lobart"));
    check("postep", shows("7 / 20"));
    check("grupy", shows(tr("In progress")) && shows(tr("Finished")) && buttons(view().list).len() == 3);

    click(buttons(view().list)[1]);
    check("dwa cele", view().chosen == "wolves" && shows("0 / 3") && shows("1 / 1"));
    fakeMissions(9);
    frame();
    check("odswiezenie zostawia wybor", view().chosen == "wolves");

    click(buttons(view().list)[2]);
    check("ukonczonej nie da sie porzucic", buttons(view().details.box).len() == 0);
}

function abandoning() {
    click(buttons(view().list)[0]);
    FakeGame.sent.clear();
    click(buttons(view().details.box)[0]);
    check("najpierw pyta", FakeGame.sent.len() == 0 && Ui.activeWindow() != Ui.opened("player.missions"));
    tap(KEY_ESCAPE);
    check("rozmyslil sie", FakeGame.sent.len() == 0 && view() != null);
    click(buttons(view().details.box)[0]);
    tap(KEY_RETURN);
    check("porzuca", FakeGame.sent.len() == 1 && FakeGame.sent[0].abandon == "MIS_LOBART_TURNIPS");
    tap(KEY_L, 'l');
    check("L zamyka", view() == null && !Ui.isOpen());
}

function progress() {
    local pick = @(have) CSharpProtocol.handlers[MissionProgressMessage]({ title = "Rzepa", item = "Rzepa", have = have, need = 20, receiver = "Lobart" });
    pick(1);
    pick(2);
    frame();
    check("jeden dymek", Ui.toasts.len() == 1 && shows("Rzepa: 2 / 20"));
    pick(20);
    frame();
    check("komplet", Ui.toasts.len() == 1 && shows("masz już wszystko"));
    frame(6000);
    frame();
    check("dymek znika", Ui.toasts.len() == 0);
    pick(3);
    frame();
    check("nowy dymek", Ui.toasts.len() == 1 && shows("Rzepa: 3 / 20"));
    frame(6000);
    frame();
    fakeMissions();
    check("wiadomosc bez okna nic nie otwiera", !Ui.isOpen());
}

function fromMenu() {
    tap(KEY_ESCAPE);
    menuOpenPage("player.missions");
    frame();
    tap(KEY_ESCAPE);
    check("z menu wraca do menu", Ui.opened("menu.main") != null);
    tap(KEY_ESCAPE);

    foreach (block in [@(on) Fake.chatOpen = on, @(on) NpcbEditor.visible = on]) {
        block(true);
        tap(KEY_L, 'l');
        check("zablokowany", view() == null);
        block(false);
    }

    tap(KEY_L, 'l');
    local window = Ui.opened("player.missions").weakref();
    local model = view().weakref();
    tap(KEY_ESCAPE);
    frame();
    check("okno i model zwolnione", window.ref() == null && model.ref() == null);
}

finish(function() {
    fire("onInit");
    opening();
    reading();
    abandoning();
    progress();
    fromMenu();
});
