// Shared parts of the lobby windows.
function lobbyHeading(card, title) {
    card.add(UiText({ text = title, align = "center", color = UiTheme.flatTitle }));
    card.add(UiOrnament());
}

function lobbyCentre(title) {
    local window = UiWindow({ frameless = true, movable = false, closable = false, padding = 0, w = 0 });
    local card = window.add(UiCard({ w = 380, padding = 24, gap = 8, scroll = "none" }));
    lobbyHeading(card, title);
    return { window = window, card = card };
}

function lobbySide(title) {
    local window = UiWindow({
        frameless = true,
        movable = false,
        closable = false,
        padding = 0,
        w = "100%",
        h = "100%",
    });

    local row = window.add(UiRow({ flex = 1, padding = 28, gap = 0 }));
    local card = row.add(UiCard({ w = 400, padding = 24, gap = 10 }));
    lobbyHeading(card, title);
    row.add(LobbyTurntable({ flex = 1 }));
    return { window = window, card = card };
}

function lobbyInput(card, caption, options) {
    options.h <- 32;
    options.flat <- true;
    card.add(UiText({ text = caption, color = UiTheme.flatDim }));
    return card.add(UiInput(options));
}

function lobbyButton(parent, text, run, options = null) {
    local button = UiFlatButton({ text = text, h = 36, onClick = @(control) run() });
    return parent.add(options != null ? button.set(options) : button);
}

class LobbyProblem extends UiText {
    constructor() {
        base.constructor({ wrap = true, align = "center", color = MenuAttitudes.hostile.color, visible = false });
    }

    function say(problem) {
        set({ text = problem, visible = problem != "" });
    }
}

// The view keeps only a weak reference: the window owns the view through its tag.
function lobbyHandOver(view) {
    local window = view.window;
    view.window = window.weakref();
    return window;
}
