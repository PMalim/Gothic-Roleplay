function sent(name) {
    return FakeGame.sent.filter(@(i, message) typeof message == "table" && name in message);
}

function shown() {
    return Ui.opened("player.life");
}

function ctrl() {
    fire("onKeyDown", KEY_LCONTROL);
    fire("onKeyUp", KEY_LCONTROL);
    frame();
}

function standAt(x, y, z) {
    fakePerson(heroId, "Bohater");
    FakeGame.people[heroId].position = { x = x, y = y, z = z };
    frame(250);
    frame();
}

function places() {
    CSharpProtocol.handlers[PlacesMessage]({
        ids = ["job:drewno:0", "spot:tablica"],
        hints = [uiPl("Piłuj drewno"), "Tablica"],
        x = [1000, 1300],
        y = [100, 100],
        z = [0, 0],
        angles = [0, 90],
        reach = [250, 250],
        models = ["", "NW_MISC_SIGN_01.3DS"],
    });
    check("stawia tylko to, co ma model", LifeProps.vobs.len() == 1 && FakeProps.len() == 1);

    standAt(0.0, 100.0, 0.0);
    check("z daleka nic", LifePlaces.near == null && LifeHints.shown == null);
    ctrl();
    check("z daleka nie uzywa", sent("place").len() == 0);

    standAt(1100.0, 100.0, 0.0);
    check("podpowiedz przy blizszym", LifePlaces.near != null && LifePlaces.near.id == "job:drewno:0" && LifeHints.shown != null);
    ctrl();
    check("Ctrl uzywa miejsca", sent("place").len() == 1 && sent("place")[0].place == "job:drewno:0");

    local chest = MobInter("CHESTBIG");
    check("skrzynia nalezy do serwera", fire("onMobInterStartInteraction", heroId, chest) && sent("place").len() == 2);
    check("serwer dostaje miejsce skrzyni", sent("place").top().place == "chest:0,0,100");
    check("cudza skrzynia i inne obiekty zostaja", !fire("onMobInterStartInteraction", 5, chest) && !fire("onMobInterStartInteraction", heroId, MobInter("BENCH")));

    standAt(1100.0, 900.0, 0.0);
    check("skrzynia z dala od miejsc tez", fire("onMobInterStartInteraction", heroId, chest) && sent("place").len() == 3);
    check("pietro wyzej to nie to miejsce", LifePlaces.near == null && LifeHints.shown == null);
}

function hidden() {
    CSharpProtocol.handlers[PlacesMessage]({
        ids = ["find:MIS_VINO_WINE:0"],
        hints = ["Wino"],
        x = [1000],
        y = [100],
        z = [0],
        angles = [40],
        reach = [160],
        models = ["ITFO_WINE.3DS"],
    });
    check("wino lezy w swiecie tego gracza", LifeProps.vobs.len() == 1 && FakeProps.len() == 1);

    standAt(1100.0, 100.0, 0.0);
    fakePerson(7, "Skolopendromorf");
    FakeGame.people[7].position = { x = 1150.0, y = 100.0, z = 0.0 };
    FakeGame.focus = 7;
    check("zywy straznik zaslania wino", lifePlaceCovered(getFocusNpc()));

    FakeGame.people[7].dead <- true;
    check("martwy juz nie", !lifePlaceCovered(getFocusNpc()));
    FakeGame.focus = -1;
    delete FakeGame.people[7];
    ctrl();
    check("Ctrl podnosi wino", sent("place").top().place == "find:MIS_VINO_WINE:0");
}

function windows() {
    fakeLifeWindow("board");
    frame();
    check("tablica", shown() != null && shown().tag.id == "board");
    click(buttonOf(shown(), "take"));
    local last = sent("lifeWindow");
    check("przycisk wiersza", last.len() == 1 && last[0].action == "take" && last[0].key == "2" && last[0].values.len() == 0);

    fakeLifeWindow("notice");
    frame();
    local inputs = shown().tag.inputs;
    check("trzy pola", inputs.len() == 3 && inputs[1] instanceof UiTextArea && !(inputs[0] instanceof UiTextArea));
    inputs[0].setText("Wilki");
    fakeLifeWindow("notice");
    frame();
    check("napisane zostaje", shown().tag.inputs[0].text == "Wilki");
    click(buttonOf(shown(), "pin"));
    check("wysyla pola", sent("lifeWindow")[1].values[0] == "Wilki");

    fakeLifeWindow("board");
    frame();
    check("nowe okno bez pol", shown().tag.inputs.len() == 0);
    CSharpProtocol.handlers[LifeWindowMessage]({ window = "", title = "" });
    frame();
    check("serwer zamyka", shown() == null);
}

function chests() {
    local played = FakeWorker.played;
    local before = played.len();
    fire("onMobInterStartInteraction", heroId, MobInter("CHESTBIG"));
    check("bez zgody serwera nie klęka", played.len() == before);

    fakeLifeWindow("lock");
    frame();
    check("klęka przy zamku", played.top() == "T_CHESTBIG_STAND_2_S0");
    click(buttonOf(shown(), "left"));
    check("wytrych w lewo", played.top() == "T_CHESTBIG_S0_PICKLEFT" && sent("lifeWindow").top().action == "left");
    click(buttonOf(shown(), "right"));
    check("wytrych w prawo", played.top() == "T_CHESTBIG_S0_PICKRIGHT");

    local turns = played.len();
    fakeLifeWindow("store");
    frame();
    check("otwarta: klęczy dalej", played.len() == turns && shown().tag.id == "chest");
    CSharpProtocol.handlers[LifeWindowMessage]({ window = "", title = "" });
    frame();
    check("wstaje po zamknieciu", played.top() == "T_CHESTBIG_S0_2_STAND" && !LifeChest.isKneeling);

    turns = played.len();
    fakeLifeWindow("board");
    frame();
    CSharpProtocol.handlers[LifeWindowMessage]({ window = "", title = "" });
    frame();
    check("tablica bez klękania", played.len() == turns);
}

function sheep() {
    local before = sent("lifeWindow").len();
    fakeLifeWindow("livestock");
    frame();
    click(buttonOf(shown(), "feed"));
    check("karmi wybranym jedzeniem", sent("lifeWindow").len() == before + 1 && sent("lifeWindow").top().action == "feed" && sent("lifeWindow").top().key == "ITPL_BEET");
    click(buttonOf(shown(), "lead"));
    check("zabiera owce", sent("lifeWindow").top().action == "lead" && sent("lifeWindow").top().key == "");
    CSharpProtocol.handlers[LifeWindowMessage]({ window = "", title = "" });
    frame();
}

function company() {
    tap(KEY_K, 'k');
    check("K pyta o bractwo", sent("company").len() == 1);
    fakeLifeWindow("company");
    frame();
    tap(KEY_K, 'k');
    check("K zamyka bractwo", shown() == null && sent("company").len() == 1);
}

finish(function() {
    fire("onInit");
    places();
    hidden();
    windows();
    chests();
    sheep();
    company();
    CSharpProtocol.handlers[PlacesMessage]({ ids = [], hints = [], x = [], y = [], z = [], angles = [], reach = [], models = [] });
    frame(250);
    check("po zmianie tresci stare znikaja", LifeProps.vobs.len() == 0 && FakeProps.len() == 0 && LifePlaces.near == null);
});
