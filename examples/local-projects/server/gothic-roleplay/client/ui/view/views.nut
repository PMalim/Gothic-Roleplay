// Views: windows with a name, built on demand and rebuilt after a change of the screen.
UiViews <- { defs = {}, opened = {} };

function uiViewKind(name) {
    local definition = UiViews.defs[name];
    if (typeof definition != "table") {
        return "";
    }

    local at = UiSizeClasses.find(Ui.sizeClass);
    foreach (step in [0, 1, -1, 2, -2]) {
        local i = at + step;
        if (i >= 0 && i < UiSizeClasses.len() && UiSizeClasses[i] in definition) {
            return UiSizeClasses[i];
        }
    }

    throw "UI: widok '" + name + "' has no layout (small, medium, large)";
}

function Ui::view(name, definition) {
    UiViews.defs[name] <- definition;
}

function Ui::opened(name) {
    if (!(name in UiViews.opened)) {
        return null;
    }

    local window = UiViews.opened[name].window;
    if (window != null && !window.destroyed) {
        return window;
    }

    delete UiViews.opened[name];
    return null;
}

function Ui::open(name, data = null) {
    if (!(name in UiViews.defs)) {
        throw "UI: unknown view '" + name + "'";
    }

    local window = Ui.opened(name);
    if (window != null) {
        return window.show();
    }

    local kind = uiViewKind(name);
    local definition = UiViews.defs[name];
    local build = kind == "" ? definition : definition[kind];
    window = build(data);

    if (window.id == "") {
        window.id = name;
    }

    UiViews.opened[name] <- { window = window.weakref(), kind = kind };
    return window.show();
}

function Ui::closeView(name) {
    local window = Ui.opened(name);
    if (window != null) {
        window.close();
    }
}

function Ui::toggle(name, data = null) {
    local window = Ui.opened(name);
    if (window != null && window.isOpen()) {
        window.close();
    } else {
        Ui.open(name, data);
    }
}

function uiViewsResized() {
    foreach (name in UiViews.opened.keys()) {
        local window = Ui.opened(name);
        if (window == null || !window.isOpen() || UiViews.opened[name].kind == uiViewKind(name)) {
            continue;
        }

        local data = window.onRebuild != null ? window.onRebuild(window) : null;
        window.onClose = null;
        window.close();
        Ui.open(name, data);
    }
}
