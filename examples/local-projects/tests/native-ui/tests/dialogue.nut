function sentLast() {
    return FakeGame.sent.len() > 0 ? FakeGame.sent.top() : null;
}

function skipLines() {
    while (dialogueStage().isSpeaking()) {
        tap(KEY_SPACE);
    }
}

function texts() {
    return visibleViews().filter(@(i, view) view instanceof Label).map(@(view) view.text);
}

function talking() {
    fakeDialogue(uiPl("Kim jesteś?"));
    frame();
    local stage = dialogueStage();
    check("rozmowa otwarta", stage != null && Fake.controlsOff && FakeGame.angle == 90.0);
    check("najpierw pyta gracz", stage.isSpeaking() && texts().find(uiPl("Kim jesteś?")) != null);
    check("wybor ukryty w trakcie kwestii", !stage.choices.shown);
    frame(20000);
    frame();
    check("potem odpowiada NPC", stage.isSpeaking() && texts().find("Bosper") != null);
    frame(20000);
    frame();
    check("potem wybor", !stage.isSpeaking() && stage.choices.shown && !stage.subtitle.shown);
    check("koniec na liscie", texts().find("KONIEC") != null);
}

function choosing() {
    local stage = dialogueStage();
    tap(KEY_DOWN);
    check("strzalka", stage.choices.selected == 1);
    tap(KEY_UP);
    tap(KEY_UP);
    check("strzalka zawija", stage.choices.selected == 5);
    tap(KEY_DOWN);
    tap(KEY_RETURN);
    check("Enter wysyla", sentLast().option == 0 && stage.isWaiting && !stage.choices.shown);
    local count = FakeGame.sent.len();
    tap(KEY_RETURN);
    check("bez podwojnego wyboru", FakeGame.sent.len() == count);

    fakeDialogue();
    skipLines();
    clickAt(stage.choices.rx + 40, stage.choices.ry + uiPx(10) + uiPx(DialogueRowHeight) * 2 + 5);
    check("mysz wybiera", sentLast().option == 2);

    fakeDialogue();
    skipLines();
    tap(KEY_4);
    check("cyfra wybiera", sentLast().option == 3);
}

function lockedChoice() {
    CSharpProtocol.handlers[DialogueMessage]({
        npc = 40,
        name = "Mirka",
        question = "",
        answer = "Czego ci trzeba?",
        options = [uiPl("Nauczysz mnie? (50 złota)"), "KONIEC"],
        locked = [true, false],
    });
    skipLines();
    local stage = dialogueStage();
    local count = FakeGame.sent.len();
    tap(KEY_RETURN);
    clickAt(stage.choices.rx + 40, stage.choices.ry + uiPx(10) + 5);
    check("brak wymogu blokuje wybor", FakeGame.sent.len() == count && stage.choices.shown);
    check("wyszarzona", stage.choices.colorOf(0) == DialogueColors.locked && stage.choices.colorOf(1) != DialogueColors.locked);
    tap(KEY_2);
    check("pozostale dzialaja", sentLast().option == 1);
}

function trading() {
    fakeDialogue();
    skipLines();
    tap(KEY_5);
    FakeGame.items = fakeInventory();
    fakeTrade();
    frame();
    local view = Ui.opened("dialogue.trade").tag;
    check("handel nad rozmowa", Ui.activeWindow() == Ui.opened("dialogue.trade"));
    check("towary", view.goods.offers.len() == 3 && !view.deal.button.isEnabled());

    local offered = view.belongings.offers.len();
    local free = playerItemEntries().filter(@(i, entry) !entry.equipped).len();
    check("bez zalozonych", offered == free && offered < FakeGame.items.len());

    click(view.goods.grid.children[1]);
    view.deal.amountInput.setValue(12);
    frame();
    click(view.deal.button);
    check("kupno", sentLast().buys && sentLast().item == "ITRW_ARROW" && sentLast().amount == 12);

    click(view.goods.grid.children[2]);
    check("za drogie", !view.deal.button.isEnabled() && view.deal.amountInput.value == 1);

    click(view.belongings.grid.children[0]);
    click(view.deal.button);
    check("sprzedaz", !sentLast().buys && sentLast().item == view.belongings.offers[0].instance);

    fakeTrade(500);
    frame();
    click(view.goods.grid.children[2]);
    check("po zmianie zlota stac", view.deal.button.isEnabled());

    tap(KEY_ESCAPE);
    check("Esc wraca do rozmowy", Ui.opened("dialogue.trade") == null && dialogueStage().choices.shown);
    tap(KEY_DOWN);
    check("klawisze znow dzialaja", dialogueStage().choices.selected == 1);
}

function ending() {
    tap(KEY_ESCAPE);
    check("Esc konczy", dialogueStage() == null && sentLast().option == DialogueEndOption);
    check("sterowanie wraca", !Fake.controlsOff);

    fakeDialogue();
    skipLines();
    fakeTrade();
    frame();
    local count = FakeGame.sent.len();
    CSharpProtocol.handlers[DialogueEndMessage]({ npc = 40 });
    frame();
    check("serwer konczy", dialogueStage() == null && Ui.opened("dialogue.trade") == null);
    check("bez odpowiedzi do serwera", FakeGame.sent.len() == count);

    fakeTrade();
    frame();
    check("handel bez rozmowy nie otwiera sie", !Ui.isOpen());
    check("nic nie zostalo", visibleViews().len() == 0);
}

getPlayerName <- @(id) id == heroId ? "Ja" : null;
getPlayerPosition <- @(id) ({ x = 0.0, y = 0.0, z = 0.0 });

finish(function() {
    fire("onInit");
    Vitals.enabled = false;
    talking();
    choosing();
    lockedChoice();
    trading();
    ending();
});
