// An example of a view that does not take the mouse.
Ui.view("demo.hud", function(data) {
    local window = UiWindow({
        capture = false,
        closable = false,
        movable = false,
        anchor = "bottom-left",
        x = 20,
        y = 20,
        safe = true,
        w = 260,
        padding = 10,
        responsive = { small = { w = 200 } },
    });

    window.add(UiText({ text = "Bezimienny", color = UiTheme.title }));
    window.add(UiProgress({ value = 70, text = "70 / 100" }));
    window.add(UiProgress({ value = 30, text = "30 / 50", max = 50, file = "BAR_MANA.TGA" }));
    return window;
});
