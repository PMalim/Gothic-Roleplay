function say(id, text) {
    fire("onPlayerMessage", id, 255, 255, 255, text);
    frame();
}

function openChat() {
    tap(KEY_T, 't');
    frame(100);
}

function shownTexts() {
    return visibleViews().filter(@(i, view) view instanceof Label).map(@(view) view.text);
}

function withKey(modifier, action) {
    Fake.down[modifier] <- true;
    action();
    delete Fake.down[modifier];
    frame();
}

function pointIn(row, characters) {
    local log = chatView().log;
    local entry = log.rows()[log.top + row];

    return {
        x = log.rx + log.widthOf(entry.entry, entry.from, entry.from + characters) + 1,
        y = log.ry + row * log.linePx() + 5,
    };
}

function select(fromRow, from, toRow, to) {
    local start = pointIn(fromRow, from);
    local stop = pointIn(toRow, to);
    press(start.x, start.y);
    moveTo(stop.x, stop.y);
    release();
    Fake.now += 500;
}

function messages() {
    fakePerson(0, "Bohater");
    fakePerson(1, "Cwaniak77");
    fakeIdentity(1, "bbbb");
    playersGet(1).remember("Bennet", "friend", "");
    say(1, "Witaj w kuzni");
    say(null, "Serwer: porzadek");
    local texts = shownTexts();
    check("imie osobno od tresci", texts.find("Bennet: ") != null && texts.find("Witaj w kuzni") != null);
    check("wiadomosc serwera", texts.find("Serwer: porzadek") != null);
    check("bez przechwycenia myszy", !Ui.capturing && !Fake.cursorOn && !Fake.controlsOff);
}

function typing() {
    openChat();
    local view = chatView();
    check("T otwiera", chatIsTyping() && Ui.focus == view.input && Fake.cursorOn && Fake.controlsOff);
    check("litera T nie wpada", view.input.text == "");
    check("gest od razu", FakeChat.gestures == 1);
    frame(3000);
    check("gest sie powtarza", FakeChat.gestures == 2);
    FakeChat.animation = "T_DIALOGGESTURE_05";
    frame(3000);
    check("trwajacy gest nie jest przerywany", FakeChat.gestures == 2);
    FakeChat.animation = "S_RUN";
    FakeGame.weapon = 3;
    frame(3000);
    check("z bronia bez gestow", FakeChat.gestures == 2);
    FakeGame.weapon = 0;

    type("Czesc t");
    check("pisanie", view.input.text == "Czesc t");
    tap(KEY_RETURN);
    check("wyslane", fakeSpeech().top().text == "Czesc t" && fakeSpeech().top().mode == 0 && !chatIsTyping());
    check("sterowanie wraca", !Fake.cursorOn && !Fake.controlsOff && !Ui.isOpen());
    local gestures = FakeChat.gestures;
    frame(9000);
    check("koniec gestow", FakeChat.gestures == gestures);

    openChat();
    tap(KEY_RETURN);
    check("puste zamyka bez wysylania", fakeSpeech().len() == 1 && !chatIsTyping());
    openChat();
    type("porzucone");
    check("esc nie otwiera menu gry", tap(KEY_ESCAPE));
    check("esc zamyka", !chatIsTyping() && fakeSpeech().len() == 1 && view.input.text == "");
}

function modes() {
    local view = chatView();
    openChat();
    tap(KEY_TAB);
    check("Tab: szept", view.mode.title == tr("Whisper") && view.modeButton.text == tr("Whisper"));
    tap(KEY_TAB);
    type("Straze!");
    tap(KEY_RETURN);
    check("krzyk wyslany", fakeSpeech().top().mode == 2 && fakeSpeech().top().text == "Straze!");
    openChat();
    check("tryb zostaje", view.mode.title == tr("Shout"));
    click(view.modeButton);
    check("przycisk zmienia tryb", view.mode.title == tr("Speech") && Ui.focus == view.input);
    withKey(KEY_LSHIFT, @() tap(KEY_TAB));
    check("shift+Tab wstecz", view.mode.title == tr("Shout"));
    tap(KEY_TAB);
    type("/help");
    tap(KEY_RETURN);
    check("komenda omija mowe", FakeChat.sent.top() == "/help" && fakeSpeech().len() == 2);

    CSharpProtocol.handlers[SpeechHeardMessage]({ player = 1, mode = 1, text = "cicho" });
    CSharpProtocol.handlers[SpeechHeardMessage]({ player = 1, mode = 2, text = "glosno" });
    CSharpProtocol.handlers[SpeechHeardMessage]({ player = 1, mode = 0, text = "zwykle" });
    frame();
    local texts = shownTexts();
    check("szept opisany", texts.find("Bennet szepcze: ") != null && texts.find("cicho") != null);
    check("krzyk opisany", texts.find("Bennet krzyczy: ") != null);
    check("mowa bez dopisku", view.log.entries.top().text == "Bennet: zwykle");
    ChatHistory.sent = ["Czesc t"];
}

function sizes() {
    local view = chatView();
    check("70% ekranu", abs(view.window.rw - Fake.screen.x * 7 / 10) <= 1);
    local line = view.log.linePx();
    say(1, "abcdefghij");
    local entry = view.log.entries.top();
    local width = view.log.widthOf(entry, 0, 10);

    chatSettingsSet("text", 150);
    chatSettingsSet("rows", 6);
    chatSettingsSet("width", 50);
    chatSettingsSet("back", 40);
    frame();
    check("wiekszy tekst", abs(view.log.linePx() - line * 3 / 2) <= 1 && view.log.widthOf(entry, 0, 10) > width * 14 / 10);
    check("wiersze", view.log.page() == 6);
    check("szerokosc", abs(view.window.rw - Fake.screen.x / 2) <= 1);
    check("tlo w spoczynku", view.window.fill.shown && !view.window.border.shown);

    ChatSettings.values = null;
    check("zapisane u gracza", chatSettings().text == 150 && chatSettings().width == 50);
    chatSettingsSet("rows", 999);
    check("granice", chatSettings().rows == 20);
    chatSettingsReset();
    frame();
    check("domyslne", chatSettings().width == 70 && !view.window.fill.shown);
    uiStore("chat", { width = "x", rows = 5 });
    ChatSettings.values = null;
    check("zepsuty zapis", chatSettings().width == 70 && chatSettings().rows == 5);
    chatSettingsReset();
}

function history() {
    openChat();
    type("/help");
    tap(KEY_RETURN);
    openChat();
    type("szkic");
    local input = chatView().input;
    tap(KEY_UP);
    check("poprzednia", input.text == "/help");
    tap(KEY_UP);
    tap(KEY_UP);
    check("najstarsza", input.text == "Czesc t");
    tap(KEY_DOWN);
    tap(KEY_DOWN);
    check("wraca szkic", input.text == "szkic");
    tap(KEY_ESCAPE);
    ChatHistory.sent = null;
    openChat();
    tap(KEY_UP);
    check("historia zapisana", input.text == "/help");
    tap(KEY_ESCAPE);
}

function copying() {
    chatView().log.wipe();
    say(1, "Pierwsza linia");
    say(1, "Druga linia");
    openChat();
    local view = chatView();

    select(0, 8, 0, 16);
    check("zaznaczony fragment", view.log.selection() == "Pierwsza");
    check("pole dalej aktywne", Ui.focus == view.input);
    withKey(KEY_LCONTROL, @() tap(KEY_C));
    check("skopiowane", Fake.clipboard == "Pierwsza");

    select(1, 5, 0, 8);
    check("wstecz przez linie", view.log.selection() == "Pierwsza linia\nBenne");

    type("abc");
    withKey(KEY_LCONTROL, @() tap(KEY_A));
    check("ctrl+A w polu", view.log.selection() == "" && view.input.selection() == "abc");
    withKey(KEY_LCONTROL, @() tap(KEY_X));
    check("wytnij", Fake.clipboard == "abc" && view.input.text == "");
    fire("onPaste", "xyz");
    frame();
    check("wklej", view.input.text == "xyz");
    withKey(KEY_LSHIFT, @() tap(KEY_LEFT));
    withKey(KEY_LCONTROL, @() tap(KEY_C));
    check("kopia z pola", Fake.clipboard == "z");
    select(0, 8, 0, 10);
    check("jedno zaznaczenie naraz", view.input.selection() == "" && view.log.selection() == "Pi");

    view.input.setText("");
    withKey(KEY_LCONTROL, @() tap(KEY_A));
    check("ctrl+A calego czatu", view.log.selection() == "Bennet: Pierwsza linia\nBennet: Druga linia");

    local spot = pointIn(1, 10);
    for (local i = 0; i < 2; i++) {
        press(spot.x, spot.y);
        release();
    }

    check("dwuklik: slowo", view.log.selection() == "Druga");
    press(spot.x, spot.y);
    release();
    check("trzy kliki: wiadomosc", view.log.selection() == "Bennet: Druga linia");

    clickAt(Fake.screen.x - 5, Fake.screen.y - 5);
    check("klik obok nie zabiera pisania", chatIsTyping() && Ui.focus == view.input);
    tap(KEY_ESCAPE);
    check("zaznaczenie znika", view.log.selection() == "");
}

function scrolling() {
    local log = chatView().log;
    log.wipe();
    for (local i = 0; i < 30; i++) {
        say(1, "wiadomosc " + i);
    }

    check("widac najnowsze", log.top == log.rows().len() - log.page());
    openChat();
    moveTo(log.rx + 5, log.ry + 5);
    fire("onMouseWheel", 1);
    local top = log.top;
    check("kolko przewija", top < log.lastTop());
    say(1, "nowa");
    check("nowa nie zrywa czytania", log.top == top);
    withKey(KEY_LSHIFT, @() tap(KEY_PRIOR));
    check("shift+page up przewija", log.top == uiMax(0, top - log.page()) && chatView().log == log);

    local spot = pointIn(0, 3);
    press(spot.x, spot.y);
    moveTo(spot.x, log.ry + log.rh + 50);
    local before = log.top;
    frame(100);
    frame(100);
    check("przeciaganie za krawedz przewija", log.top > before);
    release();
    tap(KEY_ESCAPE);
    check("po zamknieciu na dole", log.top == log.lastTop());

    for (local i = 0; i < 250; i++) {
        say(1, "x" + i);
    }

    check("limit", log.entries.len() == log.limit);
    log.wipe();
    say(1, "bardzo dlugie slowa do zawiniecia ".slice(0, 33) + strip("ab cd ef gh ij kl mn op qr st uw xy ab cd ef gh ij kl mn op qr st uw xy ab cd ef gh ij kl mn"));
    check("zawijanie", log.rows().len() > 1);
    openChat();
    log.selectAll();
    check("zawiniete kopiuje sie w jednej linii", log.selection().find("\n") == null);
    tap(KEY_ESCAPE);
}

function blocking() {
    foreach (set in [
        @(on) Fake.console = on,
        @(on) NpcbEditor.visible = on,
        @(on) NpcbCam.on = on,
    ]) {
        set(true);
        openChat();
        check("zablokowany", !chatIsTyping());
        set(false);
    }

    local window = UiWindow({ title = tr("Other") });
    window.show();
    frame();
    openChat();
    check("nie nad oknem", !chatIsTyping());
    window.close();
    frame();

    tap(KEY_F7);
    check("F7 ukrywa", !chatIsShown());
    say(1, "w ukryciu");
    openChat();
    check("ukryty nie otwiera", !chatIsTyping());
    tap(KEY_F7);
    check("F7 pokazuje", shownTexts().find("w ukryciu") != null);

    openChat();
    tap(KEY_TAB);
    check("Tab nie otwiera ekwipunku", Ui.opened("player.inventory") == null && chatIsTyping());
    tap(KEY_G, 'g');
    check("G pisze", Ui.opened("player.person") == null && chatView().input.text == "g");
    Ui.closeAll();
    frame();
    check("closeAll konczy pisanie, czat zostaje", !chatIsTyping() && chatIsShown());

    check("/chatclear", fire("onCommand", "chatclear", "") && chatView().log.entries.len() == 0);
    check("inne komendy ida dalej", !fire("onCommand", "help", ""));
}

function clipboard() {
    openChat();
    local field = chatView().input;
    type("cale zdanie");
    Fake.clipboard = "";
    withKey(KEY_LCONTROL, function() {
        fire("onKeyDown", KEY_LCONTROL);
        tap(KEY_C);
        fire("onKeyInput", KEY_C, 3);
    });
    check("ctrl+C bez zaznaczenia bierze cale pole", Fake.clipboard == "cale zdanie" && field.text == "cale zdanie");

    field.setText("");
    withKey(KEY_LCONTROL, function() {
        fire("onKeyDown", KEY_LCONTROL);
        tap(KEY_V);
        fire("onPaste", "spoza gry\r\ndruga");
        fire("onKeyInput", KEY_V, 22);
    });
    frame();
    check("ctrl+V ze schowka", field.text == "spoza gry druga" && Ui.focus == field && chatIsTyping());
    tap(KEY_ESCAPE);
}

function hear(player, mode, text) {
    CSharpProtocol.handlers[SpeechHeardMessage]({ player = player, mode = mode, text = text });
    frame();
}

function channels() {
    local view = chatView();
    foreach (log in view.logs) {
        log.wipe();
    }

    frame(1000);
    check("zaczyna od IC", view.channel == 0 && view.tabs[0].active && view.logs[0].shown && !view.logs[1].shown);
    check("zakladki widac bez pisania", view.tabs[2].shown && !view.window.capture);

    hear(1, 3, "do wszystkich");
    hear(1, 3, "jeszcze raz");
    hear(1, 4, "poza postacia");
    check("nieprzeczytane", view.tabs[1].unread == 2 && view.tabs[2].unread == 1 && view.tabs[0].unread == 0);
    check("ikona swieci", view.tabs[1].glow.shown && !view.tabs[0].glow.shown && view.tabs[1].tint() == UiTheme.flatUnread);
    check("wybrana w ciemnym zlocie", view.tabs[0].tint() == UiTheme.flatGold && view.tabs[2].tint() == UiTheme.flatUnread);
    check("zakladki bez napisow", shownTexts().find("IC") == null && shownTexts().find("OOC") == null);
    check("nie miesza sie z IC", view.log.entries.len() == 0 && shownTexts().find("do wszystkich") == null);
    hear(0, 3, "moje");
    check("wlasna wiadomosc nie swieci", view.tabs[1].unread == 2);
    say(null, "Serwer: dla kazdego");
    check("serwer pisze wszedzie", view.logs.filter(@(i, log) log.entries.top().text == "Serwer: dla kazdego").len() == 3);
    check("i nie swieci", view.tabs[2].unread == 1);

    tap(KEY_NEXT);
    check("page down bez pisania", view.channel == 1 && !chatIsTyping() && view.tabs[1].unread == 0 && !view.tabs[1].glow.shown);
    check("numer przy imieniu", view.log.entries[0].text == "Bennet [1]: do wszystkich" && shownTexts().find("do wszystkich") != null);
    tap(KEY_PRIOR);
    tap(KEY_PRIOR);
    check("page up w kolko", view.channel == 2 && view.tabs[2].unread == 0);

    openChat();
    type("szkic");
    check("OOC bez wyboru trybu", !view.modeButton.shown);
    click(view.tabs[1]);
    check("klik w zakladke", view.channel == 1 && chatIsTyping() && Ui.focus == view.input && view.input.text == "szkic");
    tap(KEY_TAB);
    check("Tab nie zmienia kanalu", view.mode.id == 3 && view.channel == 1);
    tap(KEY_RETURN);
    check("wyslane do wszystkich", fakeSpeech().top().mode == 3 && fakeSpeech().top().text == "szkic");

    openChat();
    tap(KEY_NEXT);
    type("ooc");
    tap(KEY_RETURN);
    check("wyslane w OOC", fakeSpeech().top().mode == 4);

    openChat();
    tap(KEY_NEXT);
    tap(KEY_TAB);
    local spoken = view.mode.id;
    tap(KEY_NEXT);
    tap(KEY_PRIOR);
    check("IC pamieta tryb", view.channel == 0 && view.mode.id == spoken && spoken < 3 && view.modeButton.shown);

    hear(1, 0, "zaznacz mnie");
    view.log.selectAll();
    tap(KEY_NEXT);
    tap(KEY_PRIOR);
    check("zmiana zakladki konczy zaznaczenie", view.log.selection() == "" && !view.log.quiet && view.logs[1].quiet);
    tap(KEY_ESCAPE);

    local window = UiWindow({ title = tr("Other") });
    window.show();
    frame();
    tap(KEY_NEXT);
    check("inne okno trzyma klawisz", view.channel == 0);
    window.close();
    frame();
}

function fading() {
    local log = chatView().log;
    log.wipe();
    frame(1000);
    CSharpProtocol.handlers[SpeechHeardMessage]({ player = 1, mode = 0, text = "wchodzi" });
    Ui.flush();
    local body = log.bodies[0];
    check("na poczatku niewidoczny", body.text == "wchodzi" && body.view.color.a < 60);
    frame(70);
    check("w polowie", body.view.color.a > 60 && body.view.color.a < 220);
    frame(100);
    check("po chwili pelny", body.view.color.a == 255 && log._fadeEnd == null);
}

function screens() {
    say(1, "abc def");
    openChat();
    foreach (size in [[800, 600], [1280, 720], [2560, 1440], [3840, 2160]]) {
        Fake.screen = { x = size[0], y = size[1], bpp = 32 };
        fire("onChangeResolution");
        frame();
        local window = chatView().window;
        check("miesci sie", window.rx + window.rw <= size[0] && window.ry + window.rh <= size[1]);
        check("pole w oknie", chatView().input.shown && chatView().input.ry + chatView().input.rh <= window.ry + window.rh);
    }

    tap(KEY_ESCAPE);
}

function main() {
    fire("onInit");
    messages();
    typing();
    modes();
    sizes();
    history();
    copying();
    scrolling();
    blocking();
    clipboard();
    channels();
    fading();
    screens();
}

finish(main);
