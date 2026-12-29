function view() {
    local window = Ui.opened("player.character");
    return window != null ? window.tag : null;
}

function shows(text) {
    foreach (element in visibleViews()) {
        if (element instanceof Label && element.text.find(uiPl(text)) != null) {
            return true;
        }
    }

    return false;
}

function choose(index) {
    click(view().tabButtons[index]);
    frame();
}

function saved() {
    return FakeGame.sent.filter(@(i, message) typeof message == "table" && "description" in message);
}

function opening() {
    check("statystyki gry wylaczone", FakeGame.disabledKeys[GAME_SCREEN_STATUS] == true);
    fakePerson(heroId, "Bohater");
    tap(KEY_B, 'b');
    check("B otwiera", view() != null && shows("Bohater"));
    check("pyta serwer", FakeGame.sent.filter(@(i, message) "character" in message).len() == 1);
    choose(2);
    check("przed odpowiedzia nie da sie pisac", !view().page.area.isEnabled());
    choose(4);
    check("czeka na przepisy", shows(tr("Waiting for the server...")));
    choose(0);
    fakeCharacter();
    fakeRelations();
    frame();
}

function stats() {
    check("cechy", shows(tr("Strength")) && shows("160") && shows("110"));
    check("perki", shows("Kondycja: +20") && shows("-30%"));
    check("walka", shows(tr("One-handed weapon")) && shows("30%"));
    check("gildia i czas", shows("Farma Lobarta") && shows("12 h 34 min"));
}

function living() {
    fakeLife();
    choose(0);
    check("poziom i punkty", shows(tr("Level") + " 2") && shows("1900 / 3000") && shows(tr("Learning points: ") + "12"));
    choose(1);
    check("zycie", shows("37 ") && shows("Gniady") && shows("24 min") && shows("Bractwo Rzepy"));
}

function describing() {
    choose(2);
    local page = view().page;
    check("zapisany opis w polu", page.area.text == CharacterCard.description && !page.button.isEnabled());

    click(page.area);
    page.area.setText("Brudny kaftan, b");
    page.changed(page.area.text);
    tap(KEY_B, 'b');
    check("B w polu tylko pisze", view() != null && page.area.text == "Brudny kaftan, bb");
    check("czeka na zapis", page.button.isEnabled() && shows(tr("Not saved yet")));

    choose(0);
    choose(2);
    check("zmiana zakladki zostawia szkic", view().page.area.text == "Brudny kaftan, bb");
    fakeCharacter();
    frame();
    check("odpowiedz serwera zostawia szkic", view().page.area.text == "Brudny kaftan, bb");

    click(view().page.button);
    check("wysyla opis", saved().len() == 1 && saved()[0].description == "Brudny kaftan, bb");
    CSharpProtocol.handlers[DescriptionMessage]({ player = heroId, text = "Brudny kaftan, bb" });
    frame();
    check("zapisane", CharacterCard.draft == null && !view().page.button.isEnabled() && Ui.opened("player.description") == null);
}

function relations() {
    choose(3);
    check("najsilniejsze relacje", shows(tr("Places")) && shows(tr("Characters")));
    local rows = [{ score = 5 }, { score = 0 }, { score = -60 }, { score = 20 }, { score = 1 }, { score = 2 }];
    local strongest = characterStrongest(rows).map(@(row) row.score);
    check("skrot od najsilniejszej", strongest.len() == 4 && strongest[0] == -60 && strongest[1] == 20 && strongest[3] == 2);
}

function recipes() {
    choose(4);
    check("przepisy ze stanowiskiem", shows("Sztylet") && shows("Kowadło") && shows("Rozgrzana stal x1"));
    check("ile nieznanych", shows("36"));
    fakeCharacter(false);
    frame();
    check("bez przepisow podpowiedz", view().page != null && shows("Nie znasz jeszcze"));
}

function leaving() {
    tap(KEY_B, 'b');
    check("B zamyka", view() == null && !Ui.isOpen());
    tap(KEY_B, 'b');
    check("pamieta zakladke", CharacterCard.tab == "recipes");
    local window = Ui.opened("player.character").weakref();
    local model = view().weakref();
    tap(KEY_ESCAPE);
    frame(6000);
    frame();
    check("okno i model zwolnione", window.ref() == null && model.ref() == null);

    characterWrite("Szkic");
    characterCardForget();
    check("inna postac nie dostaje szkicu", characterDraft() == "" && !CharacterCard.loaded);
}

finish(function() {
    fire("onInit");
    opening();
    stats();
    living();
    describing();
    relations();
    recipes();
    leaving();
});
