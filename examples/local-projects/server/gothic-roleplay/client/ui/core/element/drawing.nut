// What an element draws, and showing or hiding it.
function UiElement::box(texture) {
    local view = UiBox(texture);
    _views.append(view);
    Ui._restack = true;
    return view;
}

function UiElement::field() {
    local view = UiFrame(UiTheme.texFill, UiTheme.flatTile);
    _views.append(view);
    Ui._restack = true;
    return view;
}

function UiElement::frame() {
    local view = UiFrame(UiTheme.texPanel, UiTheme.flatPanel);
    _views.append(view);
    Ui._restack = true;
    return view;
}

function UiElement::outline() {
    local view = UiOutline();
    _views.append(view);
    Ui._restack = true;
    return view;
}

function UiElement::gilt() {
    local view = UiGilt();
    _views.append(view);
    Ui._restack = true;
    return view;
}

function UiElement::glyphs(font) {
    local view = UiGlyphs(font);
    _views.append(view);
    Ui._restack = true;
    return view;
}

function UiElement::place(x, y, width, height) {
    rx = x;
    ry = y;
    rw = width;
    rh = height;
    shown = true;

    if (!_built) {
        _built = true;
        build();
    }

    layout();
    paint();
}

function UiElement::conceal() {
    if (shown) {
        shown = false;
        foreach (view in _views) {
            view.hide();
        }
    }

    foreach (child in children) {
        child.conceal();
    }

    if (Ui.focus == this) {
        Ui.setFocus(null);
    }

    if (Ui.hover == this) {
        Ui.hover = null;
        Ui.hideTip();
    }

    if (Ui.grabbed == this) {
        Ui.grabbed = null;
    }
}

function UiElement::repaint() {
    if (shown && _built) {
        paint();
    }
}

function UiElement::raise() {
    foreach (view in _views) {
        view.top();
    }

    foreach (child in children) {
        child.raise();
    }
}

function UiElement::fieldTint() {
    if (!isEnabled()) {
        return UiTheme.fieldDisabled;
    }

    if (Ui.grabbed == this) {
        return UiTheme.fieldPressed;
    }

    if (Ui.focus == this) {
        return UiTheme.fieldFocus;
    }

    return Ui.hover == this ? UiTheme.fieldHover : UiTheme.field;
}

function UiElement::textTint(normal = null) {
    return isEnabled() ? (normal != null ? normal : UiTheme.text) : UiTheme.disabled;
}
