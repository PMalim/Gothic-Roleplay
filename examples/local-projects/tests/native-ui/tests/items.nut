function cardAction(instance) {
    local view = Ui.opened("player.inventory").tag;
    view.reveal(instance + "|carried");
    frame();
    return view.card;
}

function sentUses() {
    return FakeGame.sent
        .filter(@(i, message) typeof message == "table" && "use" in message)
        .map(@(message) message.use);
}

function use(player, item, hand) {
    CSharpProtocol.handlers[ItemUseStateMessage]({ player = player, item = item, hand = hand, lasting = false });
}

function using() {
    fire("onInit");
    FakeGame.items = fakeInventory();
    fakeCatalog();
    check("nieznany przedmiot", !itemCatalogHas("ITMI_GOLD") && itemCatalogHas("itfo_apple"));

    tap(KEY_TAB);
    local card = cardAction("ITFO_APPLE");
    check("wiersz z serwera", card.lineRows[0].text.text == "Zdrowie" && card.lineRows[0].count.text == "+3");
    check("wartosc z gry zostaje", card.lineRows[1].count.text == "8" && !card.lineRows[2].row.visible);
    click(card.actionButton);
    check("uzycie idzie do serwera", sentUses().len() == 1 && sentUses()[0] == "ITFO_APPLE");
    check("gra nie uzywa sama", FakeGame.used.len() == 0);

    FakeGame.weapon = 1;
    click(card.actionButton);
    check("o broni decyduje serwer", sentUses().len() == 2);
    FakeGame.weapon = 0;
    FakeGame.water = PlayerSwimmingLevel;
    click(card.actionButton);
    check("plywajac nie", sentUses().len() == 2);
    FakeGame.water = 0;

    card = cardAction("ITPO_HEALTH_01");
    check("opis bonusu w dwoch wierszach", card.lineRows[2].text.text == "Zdrowie +2/s" && card.lineRows[2].count.text == "");

    card = cardAction("ITMI_LUTE");
    check("lutnia: Uzyj", card.actionButton.text == tr("Use") && card.actionButton.isEnabled());
    use(heroId, "ITMI_LUTE", 1);
    frame(250);
    frame();
    check("lutnia w lewej rece", FakeBody.slots["ZS_LEFTHAND"] == "ITMI_LUTE");
    check("lutnia: Odloz", card.actionButton.text == tr("Drop"));
    use(4, "", 0);
    check("cudze uzycie nie rusza mojej reki", itemInUse("ITMI_LUTE"));
    use(heroId, "", 1);
    check("reka pusta", FakeBody.slots.len() == 0 && !itemInUse("ITMI_LUTE") && ItemHand.item == null);
    use(heroId, "ITMI_BROOM", 0);
    use(heroId, "", 0);
    check("bez reki", FakeBody.slots.len() == 0);

    card = cardAction("ITWR_MAP_NEWWORLD");
    click(card.actionButton);
    check("mape otwiera gra", FakeGame.used.len() == 1 && sentUses().len() == 2);
}

function gearFrom(first, items, damage, protection, needs, symbols, mana) {
    CSharpProtocol.handlers[GearMessage]({
        first = first,
        items = items,
        damage = damage,
        protection = protection,
        needs = needs,
        manaSymbols = symbols,
        mana = mana,
    });
}

function gear() {
    local sword = FakeItem("ITMW_TEST", "Miecz", ITEM_CAT_NF);
    sword.damage = 40;
    sword.condition = [4, 20];
    check("przedmiot z gry", playerItemStats(sword)[0].value == 40 && itemGearObstacle("ITMW_TEST") == "");

    gearFrom(true, ["ITMW_TEST", "ITRU_TEST"], [60, 25], [0, 0], ["2:200;8:1", ""], ["", "SPL_COST_FIREBOLT"], [0, 9]);
    check("nasze obrazenia na karcie", playerItemStats(sword).len() == 1 && playerItemStats(sword)[0].value == 60);
    check("brakuje sily", itemGearObstacle("itmw_test") == uiPl("Wymagane: Siła 200."));
    check("koszt czaru", FakeSymbols.SPL_COST_FIREBOLT == 9);
    itemGearPrepare(sword);
    check("wymagania w przedmiocie", sword.conditions[0][0] == 4 && sword.conditions[0][1] == 200 && sword.conditions[1][1] == 0 && sword.mag_circle == 1);

    gearFrom(false, ["ITMW_OTHER"], [1], [0], ["4:30;8:2"], [""], [0]);
    check("druga czesc listy", itemGearObstacle("ITMW_OTHER") == "" && itemGearFind("ITMW_TEST") != null);
    gearFrom(true, [], [], [], [], [], []);
    check("koszt czaru wraca", FakeSymbols.SPL_COST_FIREBOLT == 5 && itemGearFind("ITMW_TEST") == null);
}

function quick() {
    Ui.closeAll();
    frame();
    check("klawisze mikstur z gry wylaczone", FakeGame.disabledKeys[GAME_LAME_HEAL] && FakeGame.disabledKeys[GAME_LAME_POTION]);
    FakeGame.items.append(FakeItem("ITPO_HEALTH_02", "Ekstrakt", ITEM_CAT_POTION));
    local before = sentUses().len();
    tap(KEY_H);
    check("zdrowy nie pije", sentUses().len() == before);

    foreach (step in [[60, "ITPO_HEALTH_01"], [40, "ITPO_HEALTH_02"], [5, "ITPO_HEALTH_02"]]) {
        FakeBody.health = step[0];
        tap(KEY_H);
        check("zdrowie " + step[0] + ": " + step[1], sentUses().top() == step[1]);
    }

    before = sentUses().len();
    FakeBody.mana = 0;
    tap(KEY_J);
    check("brak mikstury many", sentUses().len() == before && Ui.toasts.len() > 0);
    Fake.chatOpen = true;
    tap(KEY_H);
    check("piszac nie pije", sentUses().len() == before);
    Fake.chatOpen = false;
}

function looks() {
    fakePerson(1, "Obcy");
    local visual = CSharpProtocol.handlers[VisualMessage];
    visual({ player = 1, effect = "FX", millis = 500 });
    visual({ player = 1, effect = "AURA", millis = -1 });
    visual({ player = 1, effect = "AURA", millis = -1 });
    check("efekty bez powtorzen", FakeBody.effects.len() == 2);
    frame(600);
    check("krotki sie konczy", FakeBody.effects.len() == 1 && FakeBody.effects[0] == "1AURA");
    FakeBody.effects = [];
    fire("onPlayerSpawn", 1);
    check("wraca po pojawieniu sie gracza", FakeBody.effects.len() == 1);
    visual({ player = 1, effect = "AURA", millis = 0 });
    check("zdjety", FakeBody.effects.len() == 0 && ItemVisuals.players.len() == 0);

    visual({ player = 1, effect = "AURA", millis = -1 });
    fakeLeave(1);
    check("wyjscie czysci", ItemVisuals.players.len() == 0);

    for (local i = 0; i < 12; i++) {
        CSharpProtocol.handlers[SoundMessage]({ player = heroId, sound = "S" + i });
    }

    check("dzwieki maja limit", FakeBody.sounds.len() == ItemSoundLimit && FakeBody.sounds[0].target == heroId);
}

function bonuses() {
    check("czas", playerBonusTime(298000) == "4:58" && playerBonusTime(1) == "0:01" && playerBonusTime(-5) == "0:00");
    fakeBonuses();
    frame();
    local window = Ui.opened("player.bonuses");
    check("okno bonusow", window != null && window.tag.times.len() == 3);
    check("nie przejmuje sterowania", !Ui.isOpen() && !Fake.controlsOff);
    foreach (name, file in PlayerBonusIcons) {
        check("ikona " + name, file.find("NPCB_") == 0);
    }

    check("ikona nieznana", playerBonusIcon("Cos") == UiTheme.texSpark);
    local drunk = PlayerBonuses.active[1];
    check("dzialania ze znaczkami", drunk.icon == UiTheme.texMug && drunk.parts.len() == 3 && !drunk.parts[1].good && drunk.parts[2].value == "-15%");
    local badges = window.tag.badges;
    check("model przedmiotu", badges[0].item.shown && badges[0].item.view.instance == "ITPO_SPEED" && badges[0].item.view.lightingswell && !badges[0].icon.shown);
    check("kafelek pod modelem", badges[0].slot.shown && badges[0].slot.w == uiPx(PlayerBonusBadgeSize));
    check("bez przedmiotu znaczek", !badges[2].item.shown && badges[2].icon.shown && badges[2].icon.file == UiTheme.texNote);
    badges = null;
    check("odliczanie", window.tag.times[0].text == "4:58");
    frame(2000);
    frame(300);
    check("czas plynie: " + window.tag.times[0].text, window.tag.times[0].text == "4:56" && window.tag.times[2].text == "0:00");

    window = null;
    tap(KEY_TAB);
    frame(300);
    check("znika pod otwartym oknem", Ui.isOpen() && Ui.opened("player.bonuses") == null);
    Ui.closeAll();
    frame(300);
    frame();
    window = Ui.opened("player.bonuses");
    check("wraca po zamknieciu", window != null);

    local old = window.weakref();
    window = null;
    CSharpProtocol.handlers[BonusesMessage]({ items = [], icons = [], names = [], parts = [], millis = [], stacks = [], harmful = [] });
    frame(6000);
    frame();
    check("puste zamyka i zwalnia okno", old.ref() == null && Ui.opened("player.bonuses") == null);
}

finish(function() {
    using();
    gear();
    quick();
    looks();
    bonuses();
});
