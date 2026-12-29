function screen(x, y) {
    Fake.screen = { x = x, y = y, bpp = 32 };
    fire("onChangeResolution");
    frame();
}

function inside(element, box) {
    return element.rx >= box.rx
        && element.ry >= box.ry
        && element.rx + element.rw <= box.rx + box.rw
        && element.ry + element.rh <= box.ry + box.rh;
}

function misplaced(element, out) {
    foreach (child in element.children) {
        if (!child.shown) {
            continue;
        }

        if (!inside(child, element)) {
            out.append(
                (child.getclass() == UiText ? child.text : typeof child)
                    + " "
                    + child.rx
                    + ","
                    + child.ry
                    + " "
                    + child.rw
                    + "x"
                    + child.rh
                    + " poza "
                    + element.rx
                    + ","
                    + element.ry
                    + " "
                    + element.rw
                    + "x"
                    + element.rh
            );
        }

        misplaced(child, out);
    }
}

function prepareLobby() {
    fakeLobby();
    fakeCharacters();
    local characters = Lobby.characters;
    lobbyEnd(12, 0);
    Lobby.characters = characters;
}

function openSample(name, data) {
    if (name == "lobby.code") {
        return Ui.open(name, "ABCD-EFGH-JKMN-PQRS");
    }

    if (name != "lobby.creator") {
        return Ui.open(name, data);
    }

    local window = Ui.open(name);
    window.tag.reached = 3;
    window.tag.draft.chooseSkin(1);
    window.tag.go(data);
    return window;
}

function samplesOf(name) {
    if (name == "lobby.login") {
        return ["login", "register", "recover"];
    }

    return name == "demo.gallery" || name == "lobby.creator" ? [0, 1, 2, 3] : [null];
}

function run() {
    fire("onInit");
    prepareLobby();
    foreach (size in [
        [800, 600, 1.0, "small"],
        [1024, 768, 1.0, "small"],
        [1280, 720, 1.0, "medium"],
        [1366, 768, 1.0, "medium"],
        [1920, 1080, 1.15, "large"],
        [2560, 1080, 1.15, "large"],
        [3440, 1440, 1.5333, "large"],
        [3840, 2160, 2.3, "large"],
        [640, 480, 0.8, "small"],
    ]) {
        screen(size[0], size[1]);

        check(
            "skala " + size[0] + "x" + size[1] + " = " + Ui.scale + " " + Ui.sizeClass,
            fabs(Ui.scale - size[2]) < 0.01 && Ui.sizeClass == size[3]
        );
    }

    foreach (user in [0.75, 1.0, 1.5, 2.0]) {
        foreach (size in [
            [640, 480],
            [800, 600],
            [1024, 768],
            [1280, 720],
            [1920, 1080],
            [3440, 1440],
            [3840, 2160],
        ]) {
            screen(size[0], size[1]);
            Ui.setUserScale(user, false);

            foreach (name in UiViews.defs.keys()) {
                foreach (data in samplesOf(name)) {
                    local window = openSample(name, data);
                    local wrong = [];
                    frame();
                    misplaced(window, wrong);

                    check(
                        name
                            + " "
                            + data
                            + " "
                            + size[0]
                            + "x"
                            + size[1]
                            + " x"
                            + user
                            + ": "
                            + (wrong.len() > 0 ? wrong[0] : ""),
                        wrong.len() == 0
                            && window.rx >= 0
                            && window.ry >= 0
                            && window.rx + window.rw <= Ui.width
                            && window.ry + window.rh <= Ui.height
                    );

                    window.close();
                }
            }
        }
    }

    Ui.setUserScale(1.0, false);

    screen(3440, 1440);

    local hud = UiWindow({
        capture = false,
        closable = false,
        anchor = "bottom-right",
        x = 20,
        y = 10,
        w = 200,
    });

    hud.add(UiText({ text = "a" }));
    hud.show();
    frame();
    check("kotwica", hud.rx + hud.rw == 3440 - uiPx(20) && hud.ry + hud.rh == 1440 - uiPx(10));
    hud.set({ safe = true });
    frame();
    check("safe 16:9", hud.rx + hud.rw == 3000 - uiPx(20));
    hud.close();
    screen(1920, 1080);

    local window = UiWindow({
        title = "a",
        w = "50%",
        h = "50%",
        responsive = { small = { w = "90%" } },
    });

    window.show();
    frame();
    check("procenty", window.rw == 960 && window.rh == 540);
    screen(1024, 768);
    check("responsive", window.rw == 922);
    window.set({ w = "80%" });
    screen(1920, 1080);
    check("set przy responsive", window.rw == 1536);
    window.set({ w = 400, h = 200 });
    frame();
    press(window.rx + 30, window.ry + 10);
    moveTo(5000, 5000);
    release();
    check("prawy dol", window.rx == 1920 - uiPx(400) && window.ry == 1080 - uiPx(200));
    screen(1280, 720);
    check("po zmianie ekranu dalej prawy dol", window.rx == 880 && window.ry == 520);
    screen(1920, 1080);
    check("i z powrotem", window.rx == 1920 - uiPx(400));
    window.close();

    local make = function() {
        local w = UiWindow({ id = "pamiec", title = "p", w = 300, resizable = true });
        w.show();
        frame();
        return w;
    };

    window = make();
    press(window.rx + 30, window.ry + 10);
    moveTo(40, 15);
    release();
    local x = window.rx;
    window.close();
    window = make();
    check("miejsce zapamietane", window.rx == x);
    window.close();

    window = UiWindow({ title = "a", w = 640 });
    local wrap = window.add(UiRow({ wrap = true }));
    local grid = window.add(UiGrid({ columns = 6, minColumn = 90 }));
    local stack = window.add(uiField("Podpis", UiInput()));

    for (local i = 0; i < 6; i++) {
        wrap.add(UiButton({ text = "Przycisk", w = 150 }));
        grid.add(UiButton({ text = "x" }));
    }

    window.show();
    frame();

    check(
        "zawijanie",
        wrap.children[2].ry == wrap.children[0].ry
            && wrap.children[3].ry > wrap.children[0].ry
            && grid.children[5].ry == grid.children[0].ry
    );

    check("podpis obok", stack.children[1].rx > stack.children[0].rx);
    window.set({ w = 300 });
    frame();

    check(
        "siatka traci kolumny",
        grid.children[1].ry == grid.children[0].ry
            && grid.children[2].ry > grid.children[0].ry
            && wrap.children[1].ry > wrap.children[0].ry
    );

    check("podpis nad polem", stack.children[1].ry > stack.children[0].ry);
    window.close();

    screen(1280, 720);
    window = UiWindow({ title = "a", w = 400 });
    local fields = [];

    for (local i = 0; i < 40; i++) {
        fields.append(window.add(UiInput()));
    }

    window.show();
    frame();

    check(
        "za wysokie okno sie przewija",
        window.rh == 720 && window.scrolling() && !fields[39].shown
    );

    moveTo(window.rx + 50, window.ry + 100);
    fire("onMouseWheel", -1);
    frame();
    check("kolko w oknie", window.first == 1);
    click(fields[3]);

    for (local i = 0; i < 30; i++) {
        tap(KEY_TAB);
    }

    check("Tab przewija do pola", Ui.focus == fields[33] && fields[33].shown);
    press(window.rx + window.rw - 14 - 5, window.strip.thumbY() + 3);
    moveTo(window.rx + window.rw - 14 - 5, 5000);
    release();
    check("pasek przewijania", fields[39].shown && window.first == window._limit);
    window.close();

    screen(1920, 1080);
    window = Ui.open("demo.inventory");
    frame();
    local wide = window.rw;
    Ui.preview(1024, 768);
    frame();

    check(
        "podglad mniejszego",
        Ui.width == 1024
            && Ui.sizeClass == "small"
            && window.rx + window.rw <= 1024
            && Ui._frame != null
    );

    Ui.preview(3840, 2160);
    frame();

    check(
        "podglad wiekszego w skali",
        Ui.width == 1920 && fabs(Ui.scale - UiRoomyScale) < 0.01 && window.rw == wide
    );

    Ui.preview();
    frame();
    check("koniec podgladu", Ui._frame == null && window.rw == wide);
    Ui.closeView("demo.inventory");

    local closed = [];

    Ui.view("dwa", {
        small = function(data) {
            return UiWindow({ title = "maly", tag = data });
        },
        large = function(data) {
            local w = UiWindow({
                title = "duzy",
                tag = data,
                onRebuild = @(w) "stan",
                onClose = @(w) closed.append(1),
            });

            return w;
        },
    });

    Ui.toggle("dwa", "start");
    frame();
    check("uklad duzy", Ui.opened("dwa").title == "duzy" && Ui.opened("dwa").tag == "start");
    screen(1024, 768);

    check(
        "przebudowa ze stanem",
        Ui.opened("dwa").title == "maly" && Ui.opened("dwa").tag == "stan" && closed.len() == 0
    );

    Ui.toggle("dwa");
    check("toggle zamyka", Ui.opened("dwa") == null);
    local thrown = false;

    try {
        Ui.open("nie ma");
    } catch (element) {
        thrown = true;
    }

    check("nieznany widok", thrown);
    chatShow(false);
    check("nic nie zostalo", visibleViews().len() == 0);
}

finish(run);
