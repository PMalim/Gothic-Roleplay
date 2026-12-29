function run() {
    UiRoomyScale = 1.0;
    fire("onInit");
    Vitals.enabled = false;
    check("skala 1080p", Ui.scale == 1.0);

    check(
        "uiPl",
        uiPl("Zażółć gęślą jaźń ŁÓDŹ")
            == "Za\xbf\xf3\xb3\xe6 g\xea\x9cl\xb9 ja\x9f\xf1 \xa3\xd3D\x8f"
    );

    check("uiPl ascii", uiPl("abc") == "abc" && uiPl("") == "" && uiPl("ą") == "\xb9");

    check(
        "lamanie",
        uiWrap("ala ma kota i psa", UiTheme.font, 60).len() > 1
            && uiWrap("a\nb", UiTheme.font, 500).len() == 2
    );

    check("dlugie slowo", uiWrap("aaaaaaaaaaaaaaaaaaaaaaaa", UiTheme.font, 50).len() > 2);

    check(
        "wielokropek",
        uiTextWidth(uiEllipsis("bardzo dlugi napis", UiTheme.font, 80), UiTheme.font) <= 80
    );

    check("font gry przywrocony", Fake.font == "FONT_DEFAULT.TGA");
    local thrown = false;

    try {
        UiButton({ txt = "x" });
    } catch (element) {
        thrown = true;
    }

    check("nieznana opcja zglasza blad", thrown);
    thrown = false;

    try {
        UiButton({ paint = 1 });
    } catch (element) {
        thrown = true;
    }

    check("metoda nie jest opcja", thrown);
    local changed = UiInput({ filter = @(t) false, onChange = @(i, t) 1 });

    changed.set({ filter = @(t) true, onChange = @(i, t) 2 }).set({
        filter = "int",
        onChange = null,
    });

    check("ponowna zmiana funkcji", changed.filter == "int" && changed.onChange == null);

    local log = [];
    local input = UiInput({ maxLength = 10, onChange = @(i, t) log.append(t) });
    local number = UiInput({ filter = "int" });

    local drop = UiDropdown({
        items = ["raz", "dwa", "trzy", { text = "cztery", value = 4 }],
        onChange = @(d, i) log.append(i),
    });

    local button = UiButton({ text = "OK", primary = true, onClick = @(b) log.append("klik") });
    local box = UiCheckbox({ text = "tak" });
    local slider = UiSlider({ min = 0, max = 10, value = 5 });
    local window = UiWindow({ title = "Test", w = 400 });

    foreach (element in [input, number, drop, button, box, slider]) {
        window.add(element);
    }

    window.show();
    frame();
    check("kursor i sterowanie", Fake.cursorOn && Fake.controlsOff && Ui.isOpen());
    check("okno na srodku", window.rx == 760 && window.rw == 400 && window.ry > 0);
    check("dzieci w oknie", slider.ry + slider.rh <= window.ry + window.rh && input.rw == 400 - 28);
    click(button);
    check("klik", log.len() == 1 && log[0] == "klik");
    press(button.rx + 5, button.ry + 5);
    moveTo(5, 5);
    release();
    check("puszczenie poza przyciskiem nie klika", log.len() == 1);

    log.clear();
    click(input);
    check("fokus i czat", Ui.focus == input && Ui.typing() && !Chat.visible);
    type("Abc def");
    check("pisanie", input.text == "Abc def" && log.len() == 7);
    tap(KEY_LEFT);
    tap(KEY_BACK);
    check("kasowanie w srodku", input.text == "Abc df" && input.caret == 5);
    Fake.down[KEY_LSHIFT] <- true;
    tap(KEY_HOME);
    delete Fake.down[KEY_LSHIFT];
    check("zaznaczenie", input.selection() == "Abc d");
    Fake.down[KEY_LCONTROL] <- true;
    tap(KEY_C, 3);
    tap(KEY_X, 24);
    delete Fake.down[KEY_LCONTROL];
    check("wytnij", Fake.clipboard == "Abc d" && input.text == "f");
    check("wklej anuluje domyslne", fire("onPaste", "123456789012345") && input.text.len() == 10);
    type("z");
    check("limit dlugosci", input.text.len() == 10);
    Fake.down[KEY_LCONTROL] <- true;
    tap(KEY_A, 1);
    delete Fake.down[KEY_LCONTROL];
    type("x");
    check("zamiana calosci", input.text == "x");
    fire("onKeyInput", 0, 0x142);
    check("unicode l", input.text == "x\xb3");
    fire("onKeyInput", 0, 0xB9 - 256);
    check("znak ujemny", input.text == "x\xb3\xb9");
    input.setText("abcdefgh");
    Fake.down[KEY_BACK] <- true;
    fire("onKeyDown", KEY_BACK);
    fire("onKeyDown", KEY_BACK);
    check("bez dubla", input.text == "abcdefg");
    frame(450);
    check("powtorzenie", input.text == "abcdef");
    delete Fake.down[KEY_BACK];
    frame(500);
    check("koniec powtarzania", input.text == "abcdef");
    log.clear();
    tap(KEY_RETURN);
    check("Enter = przycisk glowny", log.len() == 1 && log[0] == "klik");
    tap(KEY_TAB);
    check("Tab", Ui.focus == number);
    frame(50);
    type("1a2-");
    check("filtr int", number.text == "12" && number.number() == 12);
    Fake.now += 500;
    press(number.rx + 11, number.ry + 9);
    moveTo(number.rx + 28, number.ry + 9);
    release();
    check("zaznaczenie mysza", number.selection().len() > 0);
    Fake.down[KEY_LSHIFT] <- true;
    tap(KEY_TAB);
    delete Fake.down[KEY_LSHIFT];
    check("Shift+Tab", Ui.focus == input);

    log.clear();
    click(drop);
    check("lista otwarta", drop.isOpen() && Ui.popup.content.ry == drop.ry + drop.rh);

    check(
        "lista na wierzchu",
        Ui.popup.content.back.parts[0].view.zIndex > slider.track.parts[0].view.zIndex
    );

    local list = Ui.popup.content;
    clickAt(list.rx + 20, list.ry + 5 + 22 * 3 + 5);

    check(
        "wybor",
        !drop.isOpen() && drop.selected == 3 && drop.value() == 4 && log[0] == 3 && list.destroyed
    );

    click(drop);
    clickAt(5, 5);
    check("klik obok zamyka", !drop.isOpen() && drop.selected == 3);
    click(drop);
    tap(KEY_UP);
    tap(KEY_RETURN);
    check("klawiatura", !drop.isOpen() && drop.selected == 2);
    click(drop);
    check("Esc zamyka liste", tap(KEY_ESCAPE) && !drop.isOpen() && window.isOpen());
    type("d");
    check("skok litera", drop.selected == 1);
    click(drop);
    click(drop);
    check("drugi klik zamyka", !drop.isOpen());

    click(box);
    check("checkbox", box.checked);
    tap(KEY_SPACE);
    check("spacja", !box.checked);
    press(slider.rx + 11, slider.ry + 10);
    check("suwak poczatek", slider.value == 0);
    moveTo(slider.rx + 2000, slider.ry);
    check("suwak koniec", slider.value == 10);
    release();
    tap(KEY_LEFT);
    check("suwak strzalka", slider.value == 9);

    button.set({ enabled = false });
    frame();
    log.clear();
    click(button);
    check("wylaczony", log.len() == 0);
    local oldX = window.rx;
    press(window.rx + 50, window.ry + 10);
    moveTo(window.rx + 150, window.ry + 60);
    release();
    check("przesuwanie", window.rx == oldX + 100);
    press(window.rx + 50, window.ry + 10);
    moveTo(-500, -500);
    release();
    check("okno zostaje na ekranie", window.rx == 0 && window.ry == 0);
    click(input);
    Fake.chatOpen = true;
    local before = input.text;
    type("q");
    check("czat ma pierwszenstwo", input.text == before);
    Fake.chatOpen = false;
    Fake.controlsOff = false;
    frame();
    check("sterowanie wraca do UI", Fake.controlsOff);
    local answer = [];
    local dialog = Ui.confirm("Pytanie", "Na pewno?", @() answer.append(1));
    frame();
    click(input);
    check("modal blokuje okno pod spodem", Ui.focus != input);
    tap(KEY_RETURN);
    check("Enter w pytaniu", answer.len() == 1 && dialog.destroyed && window.isOpen());
    local got = [];
    Ui.prompt("Nazwa", "", @(t) got.append(t));
    frame(100);
    type("Lee");
    tap(KEY_RETURN);
    check("prompt", got.len() == 1 && got[0] == "Lee");

    Fake.screen = { x = 3840, y = 2160, bpp = 32 };
    fire("onChangeResolution");
    frame();
    check("skala 4K", Ui.scale == 2.0 && window.rw == 800);
    Fake.screen = { x = 800, y = 600, bpp = 32 };
    fire("onChangeResolution");
    frame();
    check("800x600", window.rx + window.rw <= 800 && window.ry + window.rh <= 600);
    Fake.screen = { x = 1920, y = 1080, bpp = 32 };
    fire("onChangeResolution");
    frame();
    click(input);
    tap(KEY_ESCAPE);
    check("Esc zdejmuje fokus", window.isOpen() && !Ui.typing() && Chat.visible);
    check("Esc zamyka okno", tap(KEY_ESCAPE) && window.destroyed);

    check(
        "oddane sterowanie",
        !Fake.cursorOn && !Fake.controlsOff && !Ui.isOpen() && Chat.visible && Chat.calls > 0
    );

    check("nic nie zostalo na ekranie", visibleViews().len() == 0);

    local hud = UiWindow({ capture = false, closable = false, x = 10, y = 10, w = 200 });
    hud.add(UiText({ text = "HUD" }));
    hud.show();
    frame();
    check("HUD bez kursora", !Fake.cursorOn && visibleViews().len() > 0);
    hud.hide();
    check("HUD schowany", visibleViews().len() == 0);
    hud.show();
    frame();
    check("HUD wraca", visibleViews().len() > 0);
    hud.close();
    Ui.toast("czesc", 1000);
    frame();
    check("toast", visibleViews().len() == 6);
    frame(1100);
    check("toast znika", visibleViews().len() == 0);
}

finish(run);
