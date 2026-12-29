function wait() {
    frame(250);
    frame();
}

function inventoryView() {
    return Ui.opened("player.inventory").tag;
}

function tiles() {
    return inventoryView().items.grid.children;
}

function tileOf(instance) {
    foreach (tile in tiles()) {
        if (tile.instance == instance) {
            return tile;
        }
    }

    return null;
}

function isShown() {
    return Ui.opened("player.inventory") != null;
}

function opening() {
    fire("onInit");
    FakeGame.items = fakeInventory();
    check("klawisz ekwipunku z gry wylaczony", FakeGame.disabledKeys[GAME_INVENTORY] == true);
    check("otwarcie ekwipunku z gry anulowane", fire("onOpenInventory"));

    FakeGame.mob = FakePointer("0A1");
    check("skrzynia nadal sie otwiera", !fire("onOpenInventory"));
    FakeGame.mob = NoMob;

    tap(KEY_TAB);
    check("Tab otwiera", isShown());

    tap(KEY_TAB);
    check("Tab zamyka", !isShown());

    Fake.down[KEY_TAB] <- true;
    for (local i = 0; i < 5; i++) {
        fire("onKeyDown", KEY_TAB);
        frame();
    }

    check("trzymany Tab nie miga", isShown() && Ui.focus == null);
    delete Fake.down[KEY_TAB];
    fire("onKeyUp", KEY_TAB);
    tap(KEY_ESCAPE);
    check("Esc zamyka", !isShown());

    foreach (block in [
        @(on) Fake.chatOpen = on,
        @(on) Fake.console = on,
        @(on) FakeGame.dead = on,
        @(on) NpcbEditor.visible = on,
        @(on) NpcbCam.on = on,
    ]) {
        block(true);
        tap(KEY_TAB);
        check("zablokowane otwieranie", !isShown());
        block(false);
    }

    FakeGame.inventoryKeys = [KEY_V];
    tap(KEY_V);
    check("dziala klawisz z ustawien gry", isShown());
}

function openGroup(id) {
    foreach (i, group in PlayerItemGroups) {
        if (group.id == id) {
            click(inventoryView().side.buttons[i]);
        }
    }
}

function filled() {
    return tiles().filter(@(i, tile) tile.instance != "").len();
}

function browsing() {
    local view = inventoryView();
    check("siatka 5 na 5", tiles().len() == 25 && tiles()[4].ry == tiles()[0].ry);
    check("nowy wiersz", tiles()[5].ry > tiles()[0].ry && tiles()[5].rx == tiles()[0].rx);
    check("kwadratowe pola", tiles()[0].rw == tiles()[0].rh);
    check("zlota i cechy", view.attributes.gold.text == "150" && view.attributes.strength.text == "160");

    foreach (i, count in [11, 3, 2, 1, 1, 1, 1, 2]) {
        click(view.side.buttons[i]);
        check("kategoria " + i + ": " + filled(), filled() == count);
        check("tytul " + i, view.heading.text == tr("Inventory - ") + PlayerItemGroups[i].title);
        check("podswietlona " + i, view.side.buttons[i].active);
    }

    openGroup("all");
    check("zalozone na poczatku", tiles()[1].marked && !tiles()[2].marked);

    click(tileOf("ITMW_1H_VLK_DAGGER"));
    check("tytul karty", view.card.title.text == "Sztylet");
    check("obrazenia i sila", view.card.stats[0].text.text == "5" && view.card.stats[1].text.text == "5");
    check("bez powtorzonych wierszy", view.card.lineRows[0].text.text == tr("One-handed weapon"));
    check("wartosc zostaje", view.card.lineRows[1].count.text == "7" && !view.card.lineRows[2].row.visible);
    check("pojedynczy bez ilosci", !view.card.amountInput.visible && view.card.dropButton.isEnabled());

    click(tiles()[filled()]);
    check("puste pole nic nie wybiera", view.card.title.text == "Sztylet");

    click(tileOf("ITAR_VLK_L"));
    check("karta zbroi", view.card.title.text == uiPl("Strój mieszczanina"));
    check("ochrona", view.card.stats[0].text.text == "10");

    openGroup("weapon");
    tap(KEY_RIGHT);
    check("strzalka w prawo", view.items.selectedIndex == 1);
    tap(KEY_DOWN);
    check("strzalka nie wchodzi w puste", view.items.selectedIndex == 2);
    tap(KEY_UP);
    check("strzalka w gore", view.items.selectedIndex == 0);
    tap(KEY_NEXT);
    check("PageDown zmienia kategorie", view.group == 2);
    tap(KEY_PRIOR);
    tap(KEY_PRIOR);
    tap(KEY_PRIOR);
    check("PageUp nie wychodzi poza liste", view.group == 0);
}

function slots() {
    local view = inventoryView();
    openGroup("all");
    check("dziewiec slotow", view.slots.tiles.len() == 9 && view.slots.tiles[8].number == "9");
    check("zalozony luk pod dwojka", view.slots.tiles[1].instance == "ITRW_BOW_L_01" && tileOf("ITRW_BOW_L_01").badge == "2");
    check("reszta pusta", view.slots.tiles[0].instance == "" && view.slots.tiles[2].instance == "");
    check("zbroja bez numeru", tileOf("ITAR_VLK_L").marked && tileOf("ITAR_VLK_L").badge == "");
    check("niezalozony bez numeru", tileOf("ITSC_LIGHT").badge == "");

    foreach (instance in ["ITMW_1H_VLK_DAGGER", "ITSC_LIGHT"]) {
        click(tileOf(instance));
        click(view.card.actionButton);
        wait();
    }

    check("miecz pod jedynka", tileOf("ITMW_1H_VLK_DAGGER").badge == "1" && view.slots.tiles[0].instance == "ITMW_1H_VLK_DAGGER");
    check("zwoj pod trojka", tileOf("ITSC_LIGHT").badge == "3" && view.slots.tiles[2].amount == 3);
    click(tileOf("ITFO_APPLE"));
    click(view.slots.tiles[0]);
    check("klik w slot pokazuje przedmiot", view.card.title.text == "Sztylet");
    click(view.slots.tiles[8]);
    check("pusty slot nic nie robi", view.card.title.text == "Sztylet");

    foreach (instance in ["ITMW_1H_VLK_DAGGER", "ITSC_LIGHT"]) {
        click(tileOf(instance));
        click(view.card.actionButton);
        wait();
    }

    check("zdjete znika ze slotu", view.slots.tiles[0].instance == "" && tileOf("ITSC_LIGHT").badge == "");
    tap(KEY_V);
    check("cyfry zostaja grze", !tap(KEY_1) && !tap(KEY_3) && FakeGame.used.len() == 0);
    tap(KEY_V);
}

function acting() {
    local view = inventoryView();
    openGroup("weapon");
    click(tileOf("ITMW_1H_VLK_DAGGER"));
    check("przycisk Zaloz", view.card.actionButton.text == tr("Equip"));
    FakeGame.weapon = 1;
    click(view.card.actionButton);
    wait();
    check("bron w rece blokuje", !tileOf("ITMW_1H_VLK_DAGGER").marked);
    FakeGame.weapon = 0;
    FakeGame.equipWorks = false;
    click(view.card.actionButton);
    check("nieudane zalozenie zglasza komunikat", Ui.toasts.len() > 0);
    FakeGame.equipWorks = true;
    click(view.card.actionButton);
    wait();
    check("zalozony", tileOf("ITMW_1H_VLK_DAGGER").marked);
    check("wybor zostaje po zalozeniu", view.card.title.text == "Sztylet");
    check("zalozonego nie wyrzucisz", !view.card.dropButton.enabled);
    click(view.card.actionButton);
    wait();
    check("zdjety", !tileOf("ITMW_1H_VLK_DAGGER").marked && view.card.dropButton.enabled);

    openGroup("food");
    local apple = tileOf("ITFO_APPLE");
    press(apple.rx + 9, apple.ry + 9);
    release();
    press(apple.rx + 9, apple.ry + 9);
    release();
    check("dwuklik uzywa", FakeGame.used.len() == 1 && FakeGame.used[0] == "ITFO_APPLE");
    Fake.now += 1000;
    click(tileOf("ITFO_APPLE"));
    click(tileOf("ITFO_APPLE"));
    check("dwa wolne klikniecia nie uzywaja", FakeGame.used.len() == 1);
    tap(KEY_RETURN);
    check("Enter uzywa", FakeGame.used.len() == 2);

    fire("onMouseDown", MOUSE_BUTTONRIGHT);
    check("prawy przycisk uzywa", FakeGame.used.len() == 3);
    openGroup("other");
    click(tileOf("ITMI_GOLD"));
    check("zlota nie uzyjesz", !view.card.actionButton.enabled);
}

function dropping() {
    local view = inventoryView();
    openGroup("food");
    click(tileOf("ITFO_APPLE"));
    view.card.amountInput.setValue(4);
    click(view.card.dropButton);
    check("wyslane wyrzucenie", FakeGame.sent.len() == 1);
    check("tresc", FakeGame.sent[0].item == "ITFO_APPLE" && FakeGame.sent[0].amount == 4);

    foreach (item in FakeGame.items) {
        if (item.instance == "ITFO_APPLE") {
            item.amount = 2;
        }
    }

    wait();
    check("ilosc spada", tileOf("ITFO_APPLE").amount == 2 && view.card.amountInput.value == 2);
    FakeGame.items = FakeGame.items.filter(@(i, item) item.instance != "ITFO_APPLE");
    wait();
    check("znika po ostatniej sztuce", tileOf("ITFO_APPLE") == null && !view.card.box.visible);

    FakeGame.items.append(FakeItem("ITMW_1H_VLK_DAGGER", "Sztylet", ITEM_CAT_NF));
    openGroup("weapon");
    wait();
    check("te same instancje w jednym polu", tileOf("ITMW_1H_VLK_DAGGER").amount == 2);

    openGroup("document");
    click(tileOf("ITWR_MAP_NEWWORLD"));
    click(view.card.actionButton);
    check("czytanie zamyka okno", !isShown() && FakeGame.used.top() == "ITWR_MAP_NEWWORLD");
}

function gameScaledFont() {
    Fake.screen = { x = 2560, y = 1440, bpp = 32 };
    Fake.fontScale = 1.0;
    fire("onChangeResolution");
    local expected = uiTextWidth("Wyrzuc", UiTheme.font);

    foreach (scale in [1.3333, 2.0, 0.75]) {
        Fake.fontScale = scale;
        fire("onChangeResolution");
        local width = uiTextWidth("Wyrzuc", UiTheme.font);
        check("szerokosc przy skali gry " + scale, abs(width - expected) <= 2);

        local drawn = uiFontScale(UiTheme.font) * scale;
        check("napis przy skali gry " + scale, fabs(drawn - Ui.scale) < 0.02);
    }

    Fake.fontScale = 1.0;
    Fake.screen = { x = 1920, y = 1080, bpp = 32 };
    fire("onChangeResolution");
}

function crowded() {
    FakeGame.items = [];
    for (local i = 0; i < 150; i++) {
        FakeGame.items.append(FakeItem("ITEM_" + (100 + i), "Rzecz " + (100 + i), ITEM_CAT_FOOD));
    }

    foreach (size in [[640, 480], [800, 600], [1366, 768], [1920, 1080], [3840, 2160]]) {
        Fake.screen = { x = size[0], y = size[1], bpp = 32 };
        fire("onChangeResolution");
        tap(KEY_V);
        local view = inventoryView();
        local window = Ui.opened("player.inventory");
        openGroup("food");
        local name = size[0] + "x" + size[1];
        check(name + " przyciski widoczne", view.card.actionButton.shown && view.card.dropButton.shown);
        check(
            name + " przyciski w oknie",
            view.card.dropButton.ry + view.card.dropButton.rh <= window.ry + window.rh
                && view.card.dropButton.rx + view.card.dropButton.rw <= window.rx + window.rw
                && window.rx >= 0
                && window.rh <= size[1]
        );

        check(name + " 5 kolumn i 5 wierszy", tiles().filter(@(i, tile) tile.shown).len() == 25);

        for (local i = 0; i < 160; i++) {
            tap(KEY_DOWN);
        }

        check(name + " strzalki przewijaja", tiles().top().selected && tiles().top().shown);
        tap(KEY_V);
    }
}

function emptyAndMemory() {
    FakeGame.items = [];
    tap(KEY_V);
    local view = inventoryView();
    check("pusty ekwipunek", filled() == 0 && !view.card.box.visible);
    tap(KEY_RETURN);
    tap(KEY_RIGHT);
    check("pusty nic nie wysyla", FakeGame.sent.len() == 1);
    FakeGame.items = fakeInventory();
    wait();
    check("nowe przedmioty bez ponownego otwierania", filled() == 11);

    fire("onPlayerDead", 7);
    check("cudza smierc nie zamyka", isShown());
    fire("onPlayerDead", heroId);
    check("smierc gracza zamyka", !isShown());

    view = null;
    frame(6000);
    frame();
    local before = Fake.views.filter(@(i, view) view != null).len();
    check("zadnych widokow po zamknieciu: " + before, before == 0);

    tap(KEY_V);
    local window = Ui.opened("player.inventory").weakref();
    local model = inventoryView().weakref();
    local tile = tiles()[0].weakref();
    tap(KEY_V);
    check("okno, model i pola zwolnione", window.ref() == null && model.ref() == null && tile.ref() == null);
}

function wornTiles() {
    return inventoryView().worn.tiles.map(@(worn) worn.tile);
}

function tapInventory() {
    if (isShown()) {
        Ui.closeView("player.inventory");
    } else {
        Ui.open("player.inventory");
    }

    frame();
}

function wornCamera() {
    local free = GameWorld.traceRayFirstHit;
    local hero = { x = 1000.0, y = 200.0, z = -500.0 };
    FakeGame.people[heroId] <- { name = "Janek", color = [255, 255, 255], near = true, position = hero };
    FakeStage.angle = 0.0;
    FakeGame.items = fakeInventory();
    tapInventory();
    wait();

    local figure = inventoryView().worn.figure;
    check("kamera oderwana od gracza", !Camera.movementEnabled && !Camera.modeChangeEnabled);
    check("ramka otwarta", !inventoryView().worn.frame.fill.shown);
    check("kamera stoi przed twarza", Camera.position.z > hero.z + 150.0 && Camera.rotation.y == 180.0);

    // The place of the hero on the screen, counted back from the camera with 90 degrees of view.
    local reach = Camera.position.z - hero.z;
    local pixel = Ui.width / (2.0 * reach);
    local x = Ui.width / 2.0 + (Camera.position.x - hero.x) * pixel;
    local y = Ui.height / 2.0 + (Camera.position.y - hero.y) * pixel;
    check("bohater na srodku ramki", fabs(x - figure.rx - figure.rw / 2.0) < 2.0 && fabs(y - figure.ry - figure.rh / 2.0) < 2.0);
    check("bohater miesci sie w ramce", 185.0 * pixel < figure.rh && 185.0 * pixel > figure.rh * 0.75);

    local dressed = wornTiles().filter(@(i, tile) tile.instance != "").len();
    local expected = FakeGame.items.filter(@(i, item) (item.flags & ITEM_FLAG_ACTIVE) != 0).len();
    check("miejsca na zalozone rzeczy: " + dressed, dressed > 0 && dressed == expected && wornTiles().len() == 8);

    press(figure.rx + 20, figure.ry + figure.rh / 2);
    moveTo(figure.rx + 60, figure.ry + figure.rh / 2);
    release();
    frame();
    check("przeciaganie obraca", Camera.rotation.y != 180.0 && FakeStage.angle == 0.0);
    tapInventory();
    check("kamera oddana po zamknieciu", Camera.movementEnabled && Camera.modeChangeEnabled && !PlayerWornCamera.on);

    GameWorld.traceRayFirstHit = @(from, ray, flags) ray.z > 100.0 ? { intersect = { x = from.x, y = from.y, z = from.z + 50.0 } } : null;
    tapInventory();
    wait();
    check("sciana przed twarza: inna strona", PlayerWornCamera.turn != 0.0 && Camera.rotation.y != 180.0);
    tapInventory();

    GameWorld.traceRayFirstHit = @(from, ray, flags) { intersect = { x = from.x, y = from.y, z = from.z + 10.0 } };
    tapInventory();
    wait();
    check("sciany wokol: kamera blisko", getDistance3d(hero.x, hero.y, hero.z, Camera.position.x, Camera.position.y, Camera.position.z) < 95.0);
    tapInventory();
    GameWorld.traceRayFirstHit = free;

    tapInventory();
    wait();
    FakeBody.health -= 10;
    wait();
    wait();
    check("cios oddaje kamere", Camera.movementEnabled && isShown() && inventoryView().worn.frame.fill.shown);
    tapInventory();

    FakeGame.weapon = 3;
    tapInventory();
    wait();
    check("z bronia w rece bez kamery", Camera.movementEnabled && inventoryView().worn.frame.fill.shown);
    tapInventory();
    FakeGame.weapon = WEAPONMODE_NONE;

    RidePairs[heroId] <- {};
    check("w siodle bez kamery", !playerWornCameraAllowed());
    delete RidePairs[heroId];
}

finish(function() {
    Daytime.enabled = false;
    Vitals.enabled = false;
    opening();
    browsing();
    slots();
    acting();
    dropping();
    gameScaledFont();
    crowded();
    emptyAndMemory();
    wornCamera();
});
