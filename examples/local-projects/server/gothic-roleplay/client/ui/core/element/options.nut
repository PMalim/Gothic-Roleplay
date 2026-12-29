// Options of an element, also different ones for small screens.
function UiElement::apply(options) {
    foreach (key, value in options) {
        if (!(key in this) || key[0] == '_' || typeof getclass()[key] == "function") {
            throw "UI: unknown option '" + key + "'";
        }

        this[key] = value;
    }
}

function UiElement::set(options) {
    apply(options);
    if (_base != null) {
        foreach (key, value in options) {
            if (key in _base) {
                _base[key] = value;
            }
        }
    }

    Ui.invalidate();
    return this;
}

function UiElement::adapt() {
    if (responsive == null || _class == Ui.sizeClass) {
        return;
    }

    _class = Ui.sizeClass;
    if (_base != null) {
        foreach (key, value in _base) {
            this[key] = value;
        }
    }

    _base = null;
    if (!(_class in responsive)) {
        return;
    }

    _base = {};
    foreach (key, value in responsive[_class]) {
        if (key in this) {
            _base[key] <- this[key];
        }
    }

    apply(responsive[_class]);
}
