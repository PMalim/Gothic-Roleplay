// Opens the crafting window.
Crafting <- { chosen = "", isStarting = false };

Ui.view("player.crafting", function(data) {
    local window = menuWindow();
    window.tag = CraftView(window);
    window.tag.chosen = Crafting.chosen;
    window.onClose = function(window) {
        Crafting.chosen = window.tag.chosen;
        if (!Crafting.isStarting) {
            craftWorkLeave();
        }
    };
    return window;
});
