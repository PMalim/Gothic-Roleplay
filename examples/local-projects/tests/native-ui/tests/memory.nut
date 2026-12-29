function liveViews() {
    return Fake.views.filter(@(i, view) view != null).len();
}

function collect(element, out) {
    out.append(element.weakref());
    foreach (child in element.children) {
        collect(child, out);
    }
}

function alive(refs) {
    return refs.filter(@(i, ref) ref != null).len();
}

function selfReferencing(refs) {
    local window = UiWindow({ title = "Cykle", tag = {} });
    window.tag.self <- window;
    local input = UiInput();
    local list = UiList({ items = ["a", "b"] });
    local slider = UiSlider({ textFor = @(view) window.title });
    local drop = UiDropdown({ items = [{ text = "x", value = window }, "y"] });
    input.onChange = @(i, t) window.set({ title = input.text });
    input.filter = @(t) input != null;
    list.onSelect = @(l, i) drop.select(i);
    local tabs = UiTabs();
    local page = tabs.page("A");
    tabs.page("B").add(UiItem({ instance = "ITFO_APPLE", onClick = @(s) tabs.select(0) }));
    page.add(UiScroll()).add(UiButton({ text = "z", onClick = @(clicked) window.close() }));

    foreach (element in [input, list, slider, drop, tabs]) {
        window.add(element);
    }

    window.show();
    frame();
    tabs.select(1);
    frame();
    tabs.select(0);
    frame();
    click(input);
    frame(60);
    type("abc");
    click(drop);
    collect(Ui.popup.content, refs);
    collect(window, refs);
}

function closeFirst() {
    Ui.windows[0].close();
}

function hiddenAndDropped(refs) {
    local window = UiWindow({ title = "x" });
    window.add(UiPanel()).add(UiButton({ text = "a" }));
    window.show();
    frame();
    collect(window, refs);
    window.hide();
}

function neverShown(refs) {
    local window = UiWindow();
    window.add(UiRow()).add(UiInput());
    collect(window, refs);
}

function hoverThen(refs, action) {
    local window = UiWindow({ title = "x" });
    local panel = window.add(UiPanel());
    local button = panel.add(UiButton({ text = "a", tooltip = "t" }));
    window.show();
    frame();
    press(button.rx + 5, button.ry + 5);
    refs.append(button.weakref());
    action(panel, button);
    Fake.button = false;
    return window;
}

function detachHovered(refs) {
    return hoverThen(refs, @(panel, button) panel.detach(button));
}

function clearHovered(refs) {
    return hoverThen(refs, @(panel, button) panel.clear());
}

function closeInCallback(refs) {
    local window = UiWindow({ title = "x" });

    local button = window.add(UiButton({
        text = "a",
        onClick = function(clicked) {
            window.close();
        },
    }));

    window.show();
    frame();
    collect(window, refs);
    click(button);
}

function dialogs(refs) {
    foreach (make in [
        @() Ui.alert("a", "b"),
        @() Ui.confirm("a", "b", @() 1),
        @() Ui.prompt("a", "b", @(t) 1),
    ]) {
        collect(make(), refs);
        frame();
        tap(KEY_RETURN);
    }
}

function keepClosed() {
    local window = UiWindow({ title = "x" });
    local clicked = window.add(UiButton({ text = "a", onClick = @(clicked) window }));
    window.show();
    frame();
    window.close();
    return clicked;
}

function galleryTab(tab, refs) {
    local w = Ui.open("demo.gallery", tab);
    frame();
    collect(w, refs);
    Ui.closeView("demo.gallery");
}

function memory() {
    fire("onInit");
    check("start bez widokow", liveViews() == 0);

    local cases = {
        cykle = function(refs) {
            selfReferencing(refs);
            closeFirst();
        },
        porzucone_po_hide = hiddenAndDropped,
        nigdy_nie_pokazane = neverShown,
        zamkniete_w_callbacku = closeInCallback,
        dialogi = dialogs,
    };

    foreach (name, make in cases) {
        local refs = [];
        make(refs);
        frame(600);

        check(
            "pamiec " + name + ": elementy " + alive(refs) + "/" + refs.len(),
            refs.len() > 0 && alive(refs) == 0
        );

        check("pamiec " + name + ": widoki " + liveViews(), liveViews() == 0);
    }

    foreach (name, make in { odpiety = detachHovered, wyczyszczony = clearHovered }) {
        local refs = [];
        local window = make(refs);

        check(
            "pamiec " + name + " pod kursorem",
            alive(refs) == 0 && Ui.hover == null && Ui.grabbed == null
        );

        window.close();
        window = null;
        check("pamiec " + name + ": widoki " + liveViews(), liveViews() == 0);
    }

    local kept = keepClosed();

    check(
        "trzymana kontrolka nie trzyma widokow ani callbacku",
        liveViews() == 0 && kept.onClick == null && kept.parent == null
    );

    local thrown = false;

    try {
        kept.add(UiText());
    } catch (element) {
        thrown = true;
    }

    check("add do zniszczonego zglasza blad", thrown);
    kept.set({ text = "b" });
    kept.repaint();
    kept.click();
    frame();
    check("zniszczona kontrolka jest bezpieczna", liveViews() == 0);

    for (local i = 0; i < 60; i++) {
        Ui.open("demo.gallery", i % 4);
        Ui.open("demo.inventory");
        Ui.open("demo.hud");
        frame();

        if (i % 20 == 0) {
            Ui.preview(1024, 768);
            frame();
            Ui.preview();
            frame();
        }

        Ui.closeAll();
        Ui.closeView("demo.hud");
        frame();
    }

    Ui.toast("a", 100);
    Ui.toast("b", 100);
    frame();
    frame(200);
    check("60 otwarc wszystkich widokow: widoki " + liveViews(), liveViews() == 0);

    foreach (tab in [0, 1, 2, 3]) {
        local refs = [];
        galleryTab(tab, refs);
        frame(5000);

        check(
            "pamiec zakladka " + tab + ": elementy " + alive(refs) + "/" + refs.len(),
            refs.len() > 20 && alive(refs) == 0 && liveViews() == 0
        );
    }

    check(
        "Ui nic nie trzyma",
        Ui.windows.len() == 0
            && Ui.toasts.len() == 0
            && Ui.popup == null
            && Ui.focus == null
            && Ui.hover == null
            && Ui.grabbed == null
            && Ui._tip == null
    );
}

finish(function() {
    Daytime.enabled = false;
    Vitals.enabled = false;
    memory();
});
