// Shared parts of the menu windows.
function menuCard(window, title, width) {
    local card = window.add(UiCard({ w = width, padding = 22, gap = 10, scroll = "none" }));
    card.add(UiText({ text = title, align = "center", color = UiTheme.flatTitle }));
    card.add(UiOrnament());
    return card;
}

function menuWindow(options = null) {
    local window = UiWindow({ frameless = true, movable = false, padding = 0, w = 0 });
    return options != null ? window.set(options) : window;
}

function menuBackButton(parent, window) {
    local owner = window.weakref();
    parent.add(UiFlatButton({
        text = tr("Go back"),
        h = 30,
        flex = 1,
        tag = owner,
        onClick = @(button) button.tag.close(),
    }));
}
