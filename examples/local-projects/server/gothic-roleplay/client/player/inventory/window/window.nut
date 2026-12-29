// Opens the inventory window.
Ui.view("player.inventory", function(data) {
    local window = UiWindow({
        frameless = true,
        movable = false,
        padding = 0,
        w = 0,
        anchor = "left",
        x = 40,
        responsive = { medium = { anchor = "", x = null }, small = { anchor = "", x = null } },
    });

    window.tag = PlayerInventoryView(window);
    window.onClose = @(window) playerWornCameraStop();
    return window;
});
