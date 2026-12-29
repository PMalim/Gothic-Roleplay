// Opens and refreshes the character window.
Ui.view("player.character", function(data) {
    local window = menuWindow();
    window.tag = CharacterView(window);
    CSharpProtocol.send(CharacterRequestMessage(true));
    menuRelationsAsk();
    return window;
});

function characterWindowRefresh() {
    local window = Ui.opened("player.character");
    if (window != null) {
        window.tag.refresh();
    }
}
