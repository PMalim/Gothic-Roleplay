// Trade between players: the invitation, the offers and the consent.
function sent(field) {
    return FakeGame.sent.filter(@(i, message) typeof message == "table" && field in message);
}

function invites() {
    local ask = CSharpProtocol.handlers[ExchangeInviteMessage];
    ask({ player = 1, seconds = 30 });
    frame();
    check("pytanie widac, a grac mozna dalej", Ui.opened("player.exchange.invite") != null && !Ui.isOpen());
    tap(KEY_N);
    check("N odmawia", sent("exchangeReply").len() == 1 && !sent("exchangeReply")[0].exchangeReply && Ui.opened("player.exchange.invite") == null);
    tap(KEY_Y);
    check("bez pytania Y nic nie robi", sent("exchangeReply").len() == 1);

    ask({ player = 1, seconds = 30 });
    Ui.open("menu.main");
    frame();
    tap(KEY_Y);
    check("w innym oknie Y to litera", sent("exchangeReply").len() == 1);
    Ui.closeView("menu.main");
    frame();
    tap(KEY_Y);
    check("Y zgadza sie", sent("exchangeReply").len() == 2 && sent("exchangeReply")[1].exchangeReply);

    ask({ player = 1, seconds = 2 });
    check("pod Ctrl widac, ze ta osoba pyta", exchangeInviteFrom(1) && !exchangeInviteFrom(2));
    frame(2100);
    frame();
    check("pytanie znika po czasie", Ui.opened("player.exchange.invite") == null && !exchangeInviteFrom(1));
    ask({ player = 1, seconds = 30 });
    ask({ player = -1, seconds = 0 });
    check("serwer moze je zabrac", Ui.opened("player.exchange.invite") == null);
}

function offers() {
    fakeExchange();
    frame();
    local view = Ui.opened("player.exchange").tag;
    check("twarze i imiona", view.theirs.head.file == "NPCB_HEAD_PONY_40.TGA" && view.theirs.name.text == playersGet(1).name() && view.mine.head.own);
    check("zloto osobno", view.theirs.gold.text.find("25") == 0 && view.mine.gold.text.find("100") == 0 && view.theirs.grid.children[0].instance == "ITMW_1H_COMMON_01" && view.theirs.grid.children[2].instance == "");
    check("druga strona sie zgadza", view.theirs.consent.text == tr("Agrees to the trade") && view.mine.consent.text == tr("You have not agreed yet"));
    check("wsrod moich rzeczy nie ma zlota", view.belongings.find("ITMI_GOLD") == null && view.belongings.things.len() > 0);
    foreach (entry in playerItemEntries()) {
        if (entry.equipped) {
            check("zalozone zostaje na mnie: " + entry.instance, view.belongings.find(entry.instance) == null);
        }
    }

    local arrows = view.belongings.things.filter(@(i, thing) thing.amount > 3)[0];
    local tile = view.belongings.grid.children.filter(@(i, tile) tile.instance == arrows.instance)[0];
    click(tile);
    check("wybrana rzecz", view.belongings.chosen == arrows.instance && view.belongings.amountInput.max == arrows.amount);
    view.belongings.amountInput.setValue(3);
    click(view.belongings.giveButton);
    local offer = sent("exchangeItem").top();
    check("dodaje trzy", offer.exchangeItem == arrows.instance && offer.amount == view.given(arrows.instance) + 3);
    view.add("ITPO_HEALTH_01", 1);
    check("dokłada do tego, co juz dalem", sent("exchangeItem").top().amount == 3);

    view.belongings.goldInput.setValue(5000);
    check("nie wiecej zlota, niz mam", view.belongings.goldInput.value == view.belongings.goldInput.max);
    view.belongings.goldInput.setValue(20);
    click(view.belongings.goldButton);
    offer = sent("exchangeItem").top();
    check("zloto", offer.exchangeItem == "ITMI_GOLD" && offer.amount == 20);
    click(view.mine.grid.children[0]);
    offer = sent("exchangeItem").top();
    check("klik zabiera z powrotem", offer.exchangeItem == "ITPO_HEALTH_01" && offer.amount == 0);
    local before = sent("exchangeItem").len();
    click(view.theirs.grid.children[0]);
    check("cudzej oferty nie rusza", sent("exchangeItem").len() == before);
}

function agreeing() {
    local view = Ui.opened("player.exchange").tag;
    click(view.agreeButton);
    local consent = sent("exchangeVersion").top();
    check("zgoda na te wersje", consent.exchangeVersion == 4 && consent.hasAgreed);

    fakeExchange({ haveAgreed = true, hasPartnerAgreed = false });
    check("moge cofnac zgode", view.agreeButton.active && view.agreeButton.text == tr("Take the consent back") && !view.isWarned);
    fakeExchange({ version = 5, received = [], receivedTitles = [], receivedAmounts = [], hasPartnerAgreed = false });
    check("ostrzega o zmianie oferty", view.isWarned && view.note.text == tr("The other side has changed the offer. Look at it again before you agree."));
    fakeExchange({ version = 6, given = [], givenAmounts = [], received = [], receivedTitles = [], receivedAmounts = [] });
    check("nic za nic nie przejdzie", !view.agreeButton.isEnabled());

    Fake.screen = { x = 1280, y = 720, bpp = 32 };
    fire("onChangeResolution");
    frame();
    check("zmiana ekranu nie przerywa", Ui.opened("player.exchange") != null && Ui.opened("player.exchange").tag.message.version == 6 && sent("exchangeLeave").len() == 0);
    CSharpProtocol.handlers[ExchangeMessage]({ player = -1 });
    check("koniec od serwera", Ui.opened("player.exchange") == null && sent("exchangeLeave").len() == 0);
    fakeExchange();
    frame();
    tap(KEY_ESCAPE);
    check("Esc przerywa handel", Ui.opened("player.exchange") == null && sent("exchangeLeave").len() == 1);
}

finish(function() {
    fire("onInit");
    FakeGame.items = fakeInventory();
    FakeGame.items[2].flags = FakeGame.items[2].flags | ITEM_FLAG_ACTIVE;
    fakePerson(heroId, "Ja");
    fakePerson(1, "Obcy");
    fakeIdentity(1, "bbbb");
    fakeFace(1, 40, "Hum_Head_Pony");
    invites();
    offers();
    agreeing();
});
