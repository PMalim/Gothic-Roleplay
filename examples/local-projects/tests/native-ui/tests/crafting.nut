function sent(field) {
    return FakeGame.sent.filter(@(i, message) typeof message == "table" && field in message);
}

function stations() {
    fire("onInit");
    fakePerson(heroId, "Ja");
    local focused = null;
    getFocusVob <- @() focused;

    local anvil = MobInter("BSANVIL");
    check("przed lista gra dziala sama", !fire("onMobInterStartInteraction", heroId, anvil) && sent("station").len() == 0);
    CSharpProtocol.handlers[CraftStationsMessage]({ schemes = ["BSANVIL", "LAB"] });

    focused = "BSANVIL";
    local made = null;
    local original = MobInter;
    getroottable().MobInter = function(pointer) {
        made = original(pointer);
        return made;
    };
    fire("onTakeFocus", VOB_ITEM, null, "x");
    check("inny obiekt nietkniety", made == null);
    fire("onTakeFocus", VOB_MOB_INTER, null, "Kowadlo");
    check("kowadlo nie wymaga stali w rece", made.useWithItem == "");
    focused = "BED";
    fire("onTakeFocus", VOB_MOB_INTER, null, "Lozko");
    check("lozko zostaje", made.useWithItem != "");
    getroottable().MobInter = original;

    check("cudze uzycie", !fire("onMobInterStartInteraction", 5, anvil));
    check("lawka zostaje w grze", !fire("onMobInterStartInteraction", heroId, MobInter("BENCH")));
    check("kowadla uzywa gra", !fire("onMobInterStartInteraction", heroId, anvil));
    fire("onMobInterStateChange", heroId, anvil, -1, 0);
    check("podchodzi: jeszcze bez okna", sent("station").len() == 0);
    fire("onMobInterStateChange", heroId, anvil, 0, 1);
    check("kuje: pytanie do serwera", sent("station").len() == 1 && sent("station")[0].station == "BSANVIL");
    frame(3000);
    check("bez powtorek", sent("station").len() == 1);

    fakeCraft();
    frame();
    Ui.closeView("player.crafting");
    check("zamkniecie okna odklada mlot", sent("mobState").len() == 1 && sent("mobState")[0].mobState == -1);
    fire("onMobInterStopInteraction", heroId, anvil);
    check("odszedl", !craftIsWorking());

    fire("onMobInterStartInteraction", heroId, anvil);
    frame(3000);
    check("bez zdarzenia o pracy okno i tak przychodzi", sent("station").len() == 2);
    fakeCraft();
    frame();
    fire("onMobInterStopInteraction", heroId, anvil);
    check("cios od kowadla zamyka okno", Ui.opened("player.crafting") == null && sent("mobState").len() == 1);
}

function working() {
    local anvil = MobInter("BSANVIL");
    local progress = CSharpProtocol.handlers[CraftProgressMessage];
    fire("onMobInterStateChange", heroId, anvil, 0, 1);
    fakeCraft();
    frame();
    Ui.opened("player.crafting").tag.craft();
    check("serwer wie, ze gra juz kuje", sent("craft").top().posed);
    progress({ title = "Sztylet", number = 1, amount = 1, millis = 1000 });
    check("praca bez okna, dalej przy kowadle", Ui.opened("player.crafting") == null && craftIsWorking() && !CraftWork.leaving);

    progress({ title = "", number = 0, amount = 0, millis = 0 });
    fakeCraft();
    frame(1000);
    check("gotowe: okno wraca, bohater kuje", Ui.opened("player.crafting") != null && !CraftWork.leaving);

    progress({ title = "Sztylet", number = 1, amount = 1, millis = 1000 });
    local before = sent("mobState").len();
    itemWorkStarted(true);
    itemWorkStop();
    check("ruch w czasie pracy odklada mlot", sent("mobState").len() == before + 1);
    fire("onMobInterStopInteraction", heroId, anvil);

    fire("onMobInterStateChange", heroId, anvil, 0, 1);
    progress({ title = "", number = 0, amount = 0, millis = 0 });
    frame(1000);
    check("przerwane bez okna: odchodzi", CraftWork.leaving);
    fire("onMobInterStopInteraction", heroId, anvil);
    Ui.closeAll();
}

function window() {
    fakeCraft();
    frame();
    local view = Ui.opened("player.crafting").tag;
    local details = view.details;
    check("okno", view.heading.text == uiPl("Kowadło") && view.list.recipes.len() == 3);
    check("pierwszy przepis wybrany", view.chosen == "dagger" && details.title.text == "Sztylet");
    check("najwyzej tyle, na ile starczy", details.amountInput.max == 4 && details.button.isEnabled());
    check("nieznane", view.hint.text.find("2") != null);

    details.amountInput.setValue(3);
    details.refresh();
    check("skladniki rosna z liczba", details.rows[0].count.text == "4 / 3" && !details.rows[1].row.visible);
    check("czas rosnie z liczba", details.time.text == "Czas: 0:18");
    click(details.button);
    check("zamowienie", sent("craft").len() == 1 && sent("craft")[0].craft == "dagger" && sent("craft")[0].amount == 3 && !sent("craft")[0].posed);

    view.select("sword");
    frame();
    check("brak smoly", !details.button.isEnabled() && details.note.visible && details.rows[1].count.text == "0 / 1");
    view.craft();
    check("bez skladnikow nic nie wysyla", sent("craft").len() == 1);
    view.select("short");
    check("za slaby", !details.button.isEnabled() && details.note.text == uiPl("Wymagane: Siła 10."));

    fakeCraft();
    frame();
    check("odswiezenie trzyma wybor", view.chosen == "short");
}

function progress() {
    local handler = CSharpProtocol.handlers[CraftProgressMessage];
    handler({ title = "Sztylet", number = 1, amount = 3, millis = 1000 });
    frame();
    check("praca zamyka okno", Ui.opened("player.crafting") == null && !Ui.isOpen());
    frame(500);
    local bar = Ui.opened("player.crafting.progress").tag;
    check("pasek rosnie: " + bar.value, bar.value > 40 && bar.value < 70);
    frame(2000);
    check("pasek nie wychodzi poza koniec", bar.value == 100.0);
    bar = bar.weakref();

    handler({ title = "", number = 0, amount = 0, millis = 0 });
    frame(6000);
    frame();
    check("koniec chowa pasek", Ui.opened("player.crafting.progress") == null && bar.ref() == null);

    fakeCraft();
    check("po pracy okno wraca", Ui.opened("player.crafting") != null && Ui.opened("player.crafting").tag.chosen == "short");
    Ui.closeAll();
    tap(KEY_TAB);
    fakeCraft();
    check("nie wchodzi na inne okno", Ui.opened("player.crafting") == null);
    Ui.closeAll();

    fakeCraft(false);
    frame();
    local view = Ui.opened("player.crafting").tag;
    check("bez przepisow", !view.details.box.visible && view.hint.text.find("Nie znasz") == 0);
    view.craft();
    check("puste nic nie wysyla", sent("craft").len() == 1);
}

function titles() {
    fakeCatalog();
    check("nasza nazwa", playerItemTitle(FakeItem("ITMI_LUTE", "Lutnia", 0)) == "Lutnia barda");
    check("nazwa z gry", playerItemTitle(FakeItem("ITFO_APPLE", uiPl("Jabłko"), 0)) == uiPl("Jabłko"));
}

finish(function() {
    stations();
    window();
    progress();
    working();
    titles();
});
