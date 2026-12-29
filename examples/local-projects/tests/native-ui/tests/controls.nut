// The places clicked below are counted for the plain scale.
UiRoomyScale = 1.0;

function open(options, ...) {
    local window = UiWindow(options);
    foreach (control in vargv) {
        window.add(control);
    }

    window.show();
    frame();
    return window;
}

function hold(key) {
    Fake.down[key] <- true;
}

function let_go(key) {
    delete Fake.down[key];
}

function run() {
    fire("onInit");
    local log = [];

    local number = UiNumber({
        value = 5,
        min = 1,
        max = 10,
        onChange = @(control, value) log.append(value),
    });

    local fraction = UiNumber({ value = 0.5, min = 0.0, max = 1.0, step = 0.25 });
    local window = open({ w = 400 }, number, fraction);
    check("liczba", number.text == "5" && fraction.text == "0.50");
    clickAt(number.rx + number.rw - 12, number.ry + 5);
    check("strzalka w gore", number.value == 6 && log.top() == 6);
    clickAt(number.rx + number.rw - 12, number.ry + number.rh - 5);
    check("strzalka w dol", number.value == 5);
    tap(KEY_UP);
    check("klawisz w gore", number.value == 6);
    number.setValue(99);
    check("zakres", number.value == 10 && number.text == "10");
    frame(60);
    hold(KEY_LCONTROL);
    tap(KEY_A, 1);
    let_go(KEY_LCONTROL);
    type("77");
    check("pisanie poza zakresem", number.text == "77" && number.value == 10);
    tap(KEY_TAB);
    check("opuszczenie poprawia", number.text == "10" && Ui.focus == fraction);
    tap(KEY_UP);
    check("ulamek", fraction.value == 0.75 && fraction.text == "0.75");
    window.close();

    local area = UiTextArea({ rows = 3 });
    window = open({ w = 300 }, area);
    click(area);
    frame(60);
    type("Pierwszy");
    tap(KEY_RETURN, 13);
    type("drugi wiersz");

    check(
        "enter dodaje wiersz",
        area.text == "Pierwszy\ndrugi wiersz" && area.segments().len() == 2
    );

    tap(KEY_UP);
    check("w gore", area.rowOf(area.caret) == 0 && area.caret == 8);
    tap(KEY_HOME);
    check("home w wierszu", area.caret == 0);
    tap(KEY_DOWN);
    check("w dol", area.caret == 9);
    tap(KEY_END);
    check("end", area.caret == area.text.len());
    fire("onPaste", " a\r\nb");
    check("wklejone wiersze", area.text == "Pierwszy\ndrugi wiersz a\nb");

    for (local i = 0; i < 12; i++) {
        type(" dlugie slowo");
    }

    frame();

    check(
        "lamanie i przewijanie",
        area.segments().len() > 5 && area.top == area.segments().len() - area.page()
    );

    local joined = "";
    local all = area.segments();

    foreach (i, segment in all) {
        joined += area.text.slice(segment.from, segment.to);
        if (i + 1 < all.len() && all[i + 1].from > segment.to) {
            joined += "\n";
        }

        check(
            "wiersz miesci sie",
            area.widthOf(area.text, segment.from, segment.to) <= area.room()
        );
    }

    check("segmenty pokrywaja tekst", joined == area.text);
    fire("onMouseWheel", 1);
    check("kolko w polu", area.top < area.segments().len() - area.page());
    hold(KEY_LCONTROL);
    tap(KEY_A, 1);
    let_go(KEY_LCONTROL);
    tap(KEY_DELETE);
    check("wyczysc", area.text == "" && area.top == 0);
    window.close();

    local combo = UiCombo({
        items = ["Khorinis", "Klasztor", "Onar"],
        onPick = @(control, item) log.append(item),
    });

    window = open({ w = 300 }, combo);
    click(combo);
    frame(60);
    type("k");
    check("podpowiedzi", combo.isOpen() && Ui.popup.content.items.len() == 2);
    type("l");
    check("zwezenie", Ui.popup.content.items.len() == 1);
    tap(KEY_BACK, 8);
    check("backspace przy liscie", combo.text == "k" && Ui.popup.content.items.len() == 2);
    tap(KEY_DOWN);
    tap(KEY_DOWN);
    tap(KEY_RETURN, 13);

    check(
        "wybor podpowiedzi",
        combo.text == "Klasztor" && log.top() == "Klasztor" && !combo.isOpen()
    );

    type(" x");
    check("spacja i wlasny tekst", combo.text == "Klasztor x" && !combo.isOpen());
    clickAt(combo.rx + combo.rw - 12, combo.ry + 10);
    check("strzalka pokazuje wszystko", combo.isOpen() && Ui.popup.content.items.len() == 3);
    tap(KEY_ESCAPE);
    window.close();

    local multi = UiMultiDropdown({
        items = ["a", { text = "b", value = 7 }, "c"],
        onChange = @(d, chosen) log.append(chosen.len()),
    });

    window = open({ w = 300 }, multi);
    click(multi);
    local list = Ui.popup.content;
    clickAt(list.rx + 40, list.ry + 5 + 22 * 2 + 5);
    clickAt(list.rx + 40, list.ry + 5 + 22 + 5);

    check(
        "wiele wyborow, lista otwarta",
        multi.isOpen()
            && multi.chosen.len() == 2
            && multi.values()[0] == 7
            && multi.caption() == "b, c"
            && log.top() == 2
    );

    clickAt(list.rx + 40, list.ry + 5 + 22 + 5);
    check("odznaczenie", multi.chosen.len() == 1);
    tap(KEY_ESCAPE);
    check("esc", !multi.isOpen());
    window.close();

    local radio = UiRadio({
        items = ["raz", "dwa", { text = "trzy", value = 3 }],
        onChange = @(segment, i) log.append(i),
    });

    local toggle = UiSwitch({ text = "s" });
    window = open({ w = 500 }, radio, toggle);
    check("radio w wierszu", radio.rh == 24);
    local spot = radio.spot(2);
    clickAt(spot.x + 5, spot.y + 5);
    check("radio", radio.value() == 3 && log.top() == 2);
    tap(KEY_LEFT);
    check("radio klawisz", radio.selected == 1);
    check("znak nad ramka", radio.mark.view.zIndex > radio.frames[2].parts[0].view.zIndex);
    window.set({ w = 170 });
    frame();
    check("radio w kolumnie", radio.rh == 72);
    click(toggle);
    check("przelacznik", toggle.checked);
    window.close();

    local tree = UiTree({
        rows = 6,
        nodes = [
            {
                text = "a",
                children = [{ text = "b", children = [{ text = "c" }] }, { text = "d" }],
            },
            { text = "e" },
        ],
    });

    window = open({ w = 300 }, tree);
    check("drzewo zwiniete", tree.items.len() == 2);
    clickAt(tree.rx + 12, tree.ry + 14);
    check("rozwiniecie strzalka", tree.items.len() == 4 && tree.selected == -1);
    click(tree);
    tree.select(0);
    tap(KEY_RIGHT);
    check("w prawo wchodzi", tree.items[tree.selected].text == "b");
    tap(KEY_RIGHT);
    check("w prawo rozwija", tree.items.len() == 5);
    tap(KEY_RIGHT);
    check("lisc", tree.items[tree.selected].text == "c");
    tap(KEY_LEFT);
    check("w lewo do rodzica", tree.items[tree.selected].text == "b");
    tree.select(2);
    tree.toggleAt(0);
    check("zaznaczenie przechodzi na galaz", tree.items.len() == 2 && tree.selected == 0);
    window.close();

    local group = UiGroup({ title = "G", collapsible = true });
    local inside = group.add(UiInput());
    window = open({ w = 300 }, group);
    local tall = window.rh;
    clickAt(group.rx + 20, group.ry + 8);
    check("zwiniecie", !group.open && !inside.shown && window.rh < tall);
    tap(KEY_TAB);
    check("tab omija zwiniete", Ui.focus == group);
    tap(KEY_SPACE);
    check("spacja rozwija", group.open && inside.shown);
    window.close();

    local bind = UiKeyBind({ value = KEY_G, onChange = @(k, code) log.append(code) });
    window = open({ w = 300 }, bind);
    check("nazwa klawisza", uiKeyName(bind.value) == "G");
    click(bind);
    check("czeka", bind.wantsKeys && Ui.typing() && !Chat.visible);
    tap(KEY_TAB);

    check(
        "przypisany Tab",
        bind.value == KEY_TAB && log.top() == KEY_TAB && !Ui.typing() && Chat.visible
    );

    click(bind);
    tap(KEY_ESCAPE);
    check("esc rezygnuje", bind.value == KEY_TAB && !bind.wantsKeys && window.isOpen());
    click(bind);
    tap(KEY_BACK);
    check("backspace czysci", bind.value == -1);
    window.close();

    local color = UiColor({ value = [10, 20, 30], onChange = @(control, rgb) log.append(rgb[1]) });
    window = open({ w = 300 }, color);
    color.sliders[1].setValue(200);
    check("kolor", color.value[1] == 200 && log.top() == 200 && color.swatch.color[1] == 200);
    window.close();
    check("nic nie zostalo", visibleViews().len() == 0);
}

finish(run);
