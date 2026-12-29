// The first page of the Esc menu.
function menuOpenPage(name) {
    local page = Ui.open(name);
    page.onClose = @(window) menuReturn();
    Ui.closeView("menu.main");
}

function menuReturn() {
    if (Ui.closingAll) {
        return;
    }

    Ui.open("menu.main");
    if (isKeyPressed(KEY_ESCAPE)) {
        Ui.holdKey(KEY_ESCAPE);
    }
}

function menuAskExit() {
    Ui.confirm(tr("Leaving the game"), tr("Do you really want to quit?"), @() exitGame());
}

function menuAskLogOut() {
    Ui.confirm(tr("Logging out"), tr("Do you want to go back to the login screen?"), @() lobbyLogOut());
}

Ui.view("menu.main", function(data) {
    local window = menuWindow();
    local card = menuCard(window, "Gothic Roleplay", 300);

    foreach (item in [
        { text = tr("Back to the game"), run = @() Ui.closeView("menu.main") },
        { text = tr("Your character"), run = @() menuOpenPage("player.character") },
        { text = tr("Mission journal"), run = @() menuOpenPage("player.missions") },
        { text = tr("Relations"), run = @() menuOpenPage("menu.relations") },
        { text = tr("Settings"), run = @() menuOpenPage("menu.settings") },
        { text = tr("Log out"), run = @() menuAskLogOut() },
        { text = tr("Quit game"), run = @() menuAskExit() },
    ]) {
        local run = item.run;
        card.add(UiFlatButton({ text = item.text, h = 38, onClick = @(button) run() }));
    }

    card.add(UiOrnament());
    card.add(UiText({ text = tr("Esc: back to the game"), align = "center", color = UiTheme.flatDim }));
    return window;
});
