// Opens the window of another player.
Ui.view("player.person", function(data) {
    local window = UiWindow({ frameless = true, movable = false, padding = 0, w = 0 });
    window.tag = PlayerPersonView(window, data != null ? data : PlayerPerson(-1));
    return window;
});
