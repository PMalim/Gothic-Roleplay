fire("onInit");
FakeGame.items = fakeInventory();
FakeGame.items[2].flags = FakeGame.items[2].flags | ITEM_FLAG_ACTIVE;
FakeGame.items[3].flags = FakeGame.items[3].flags & ~ITEM_FLAG_ACTIVE;
Fake.cursor = { x = 1, y = 1 };

fakePerson(1, "Obcy");
fakePerson(heroId, "Janek");
fakeIdentity(1, "bbbb");
playersGet(1).remember("Bennet", "friend", "Kowal z farmy Onara");
fakeIdentity(heroId, "aaaa");
fakePerson(2, "Nowy");
fakeIdentity(2, "cccc");
fakeFace(heroId, 18);
fakeFace(1, 9);
fakeFace(2, 40, "Hum_Head_Pony");
fakePerson(3, "Nowa");
fakeIdentity(3, "dddd");
fakeFace(3, 144, "Hum_Head_BabeHair");
FakePings[3] <- 61;
FakePings[heroId] <- 12;
FakePings[1] <- 35;
FakePings[2] <- 118;

foreach (size in UiPreviewScreens) {
    Fake.screen = { x = size[0], y = size[1], bpp = 32 };
    Fake.fontScale = uiMax(1.0, size[1] / 1440.0 * 1.74);
    fire("onChangeResolution");
    local names = UiViews.defs.keys();
    names.sort();

    foreach (name in names) {
        if (name.find("lobby.") == 0) {
            continue;
        }

        foreach (data in name == "demo.gallery" ? [0, 1, 2, 3] : name == "player.daytime" ? [1, 6, 9, 13, 19, 22] : name == "player.vitals" ? [100, 55, 12] : name == "player.life" ? ["board", "notice", "chest", "lock", "store", "livestock", "rescue"] : name == "player.shrine" ? ["Innos", "Adanos", "Beliar"] : name == "player.character" ? [0, 1, 2, 3, 4] : [name == "player.person" || name == "player.meet" || name == "player.exchange.invite" ? playersGet(1) : null]) {
            try {
                if (name == "player.daytime") {
                    Ui.closeAll();
                    FakeClock.hour = data;
                    FakeClock.min = 20;
                }

                if (name == "player.vitals") {
                    Ui.closeAll();
                    Ui.closeView("player.vitals");
                    FakeBody.health = data;
                    CSharpProtocol.handlers[StaminaMessage]({ value = 110 - data, maximum = 100 });
                }

                Ui.open(name, name == "player.daytime" ? null : data);
                if (name == "menu.relations") {
                    fakeRelations();
                }

                if (name.find("dialogue") == 0) {
                    fakeDialogue();
                    frame();
                    dump("dialogue.subtitle@" + size[0] + "x" + size[1]);
                    dialogueStage().nextLine();
                }

                if (name == "dialogue.trade") {
                    fakeTrade();
                    Ui.opened(name).tag.select(true, "ITRW_ARROW");
                    Ui.opened(name).tag.deal.amountInput.setValue(12);
                }

                if (name == "player.character") {
                    fakeCharacter();
                    fakeLife();
                    fakeRelations();
                    CSharpProtocol.handlers[StaminaMessage]({ value = 80, maximum = 120 });
                    Ui.opened(name).tag.choose(CharacterTabs[data].id);
                }

                if (name == "player.description") {
                    Ui.closeView(name);
                    Ui.open(name, { name = "Bennet", text = CharacterCard.description });
                }

                if (name == "player.shrine") {
                    fakeShrine(data, data == "Adanos" ? "Innos" : data, data == "Beliar" ? 10000 : 0);
                }

                if (name == "player.life") {
                    fakeLifeWindow(data);
                }

                if (name == "player.missions") {
                    fakeMissions();
                }

                if (name == "player.exchange") {
                    fakeExchange();
                    Ui.opened(name).tag.belongings.goldInput.setValue(150);
                }

                if (name == "player.crafting") {
                    fakeCraft();
                    Ui.opened(name).tag.select("sword");
                }

                if (name == "player.crafting.progress") {
                    Ui.closeAll();
                    CSharpProtocol.handlers[CraftProgressMessage]({ title = "Miecz", number = 2, amount = 3, millis = 100 });
                }

                if (name == "player.bonuses") {
                    Ui.closeAll();
                    fakeBonuses();
                }

                frame();
                frame();
                if (name == "player.inventory") {
                    local figure = Ui.opened(name).tag.worn.figure;
                    print("NUI VIEW player.inventory@" + size[0] + "x" + size[1] + "|H|" + figure.rx + "|" + figure.ry + "|" + figure.rw + "|" + figure.rh + "|255|255|255|255|HERO|1|-");
                }

                dump(name + ((typeof data == "integer" || typeof data == "string") ? "." + data : "") + "@" + size[0] + "x" + size[1]);
            } catch (error) {
                print("NUI FAIL " + name + "@" + size[0] + "x" + size[1] + ": " + error);
            }

            Ui.closeView(name);
            frame();
        }
    }
}

fire("onPlayerMessage", null, 255, 200, 90, uiPl("Witaj na serwerze Gothic Roleplay. Pomoc: /help"));
fire("onPlayerMessage", 1, 255, 255, 255, uiPl("Hej, masz chwilę? Potrzebuję kogoś, kto zaniesie tę paczkę do Onara jeszcze przed zmrokiem, bo sam nie zdążę."));
CSharpProtocol.handlers[SpeechHeardMessage]({ player = 1, mode = 1, text = uiPl("Zapłacę złotem.") });
CSharpProtocol.handlers[SpeechHeardMessage]({ player = 1, mode = 2, text = uiPl("Straż! Wilki przy farmie!") });
CSharpProtocol.handlers[SpeechHeardMessage]({ player = 1, mode = 3, text = uiPl("Ktoś handluje w mieście?") });
CSharpProtocol.handlers[SpeechHeardMessage]({ player = 1, mode = 3, text = uiPl("Szukam kowala.") });

foreach (size in [[1280, 720], [1920, 1080], [2560, 1440]]) {
    Fake.screen = { x = size[0], y = size[1], bpp = 32 };
    Fake.fontScale = uiMax(1.0, size[1] / 1440.0 * 1.74);
    fire("onChangeResolution");
    frame(300);
    frame();
    dump("chat.quiet@" + size[0] + "x" + size[1]);
    chatView().start();
    chatView().input.setText(uiPl("Jasne, daj ją"));
    chatView().log.select({ id = 2, at = 8 }, { id = 2, at = 24 });
    frame();
    dump("chat.typing@" + size[0] + "x" + size[1]);
    chatView().stop();
    frame();

    FakeGame.dead = true;
    for (local i = 0; i < 20; i++) {
        frame(100);
    }

    dump("unconscious@" + size[0] + "x" + size[1]);
    FakeGame.dead = false;
    frame();
}

foreach (size in UiPreviewScreens) {
    Fake.screen = { x = size[0], y = size[1], bpp = 32 };
    Fake.fontScale = uiMax(1.0, size[1] / 1440.0 * 1.74);
    fire("onChangeResolution");
    FakeBody.health = 62;

    foreach (weapon in [0, 1]) {
        FakeGame.weapon = weapon;
        focusHide();
        frame(200);
        lookAt(20, "Lobart (20)", 2400, 3600);
        dump("focus.npc." + weapon + "@" + size[0] + "x" + size[1]);

        local spoken = NpcbSpeechText();
        local title = Focus.plate.title;
        spoken.say(weapon == 0 ? "Bywaj." : "Plony marne, a podatki coraz wyzsze, i jeszcze wilki znowu podeszly pod zagrode.", NpcbSpeech.zoom * Focus.size);
        spoken.draw(title.x + uiTextWidth(title.text, UiTheme.font, 1.1) / 2, title.y + Focus.plate.height - npcbSpeechRoom(20));
        dump("speech." + weapon + "@" + size[0] + "x" + size[1]);
        spoken.release();
        lookAt(1, "Bennet (1)", 5400, 3600);
        dump("focus.player." + weapon + "@" + size[0] + "x" + size[1]);
    }
}

getPlayerName = @(id) id == heroId ? "Edgar" : null;
getroottable().getPlayerPosition <- @(id) { x = 0.0, y = 100.0, z = 0.0 };

foreach (size in UiPreviewScreens) {
    Fake.screen = { x = size[0], y = size[1], bpp = 32 };
    Fake.fontScale = uiMax(1.0, size[1] / 1440.0 * 1.74);
    fire("onChangeResolution");
    local where = "@" + size[0] + "x" + size[1];
    fakeLobby();
    foreach (kind in ["login", "register", "recover"]) {
        lobbyShow("lobby.login", kind);
        lobbyView().problem.say(uiPl("Zły login albo hasło."));
        frame();
        dump("lobby." + kind + where);
    }

    CSharpProtocol.handlers[AccountReplyMessage]({ error = "", code = "ABCD-EFGH-JKMN-PQRS" });
    fakeCharacters();
    frame();
    dump("lobby.code" + where);
    lobbyCodeDone();
    frame();
    dump("lobby.characters" + where);
    lobbyShow("lobby.creator");
    lobbyView().reached = 3;
    foreach (step in [0, 1, 2, 3]) {
        lobbyView().draft.chooseSkin(1);
        lobbyView().go(step);
        frame();
        dump("lobby.creator." + step + where);
    }

    lobbyView().draft.chooseSex(true);
    lobbyView().refresh();
    frame();
    dump("lobby.creator.woman" + where);

    // The words only: the test world has no creatures, so the scene falls back to the conversation.
    fakePrologue();
    for (local i = 0; i < 40; i++) {
        frame(50);
    }
    dump("prologue.greeting" + where);
    foreach (question in ["home", "calling"]) {
        while (Prologue.talk.asking != question) {
            frame(50);
        }
        frame();
        dump("prologue." + question + where);
        prologueChoose(0);
    }

    CSharpProtocol.handlers[WorldEnteredMessage]({ hour = 12, minute = 0 });
    frame();
}

print("NUI DONE podglad");
