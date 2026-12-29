// Opens the picture over the scene.
Ui.view("prologue", function(data) {
    local window = UiWindow({
        frameless = true,
        movable = false,
        closable = false,
        pointer = false,
        padding = 0,
        w = "100%",
        h = "100%",
        scroll = "none",
    });

    window.tag = window.add(PrologueScreen({ flex = 1 }));
    return window;
});

function prologueScreen() {
    local window = Ui.opened("prologue");
    return window != null ? window.tag : null;
}

function prologuePointer(on) {
    local window = Ui.opened("prologue");
    if (window != null) {
        window.pointer = on;
    }
}
