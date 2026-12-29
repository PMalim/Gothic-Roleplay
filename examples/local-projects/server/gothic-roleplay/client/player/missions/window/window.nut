// Opens the journal.
Ui.view("player.missions", function(data) {
    local window = menuWindow();
    window.tag = MissionView(window);
    CSharpProtocol.send(MissionsRequestMessage(true));
    return window;
});
