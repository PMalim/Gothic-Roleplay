// Changing the text: limits, inserting and pasting.
function UiInput::accepts(value) {
    if (value.len() > maxLength) {
        return false;
    }

    if (typeof filter == "function") {
        return filter(value);
    }

    if (filter != "int" && filter != "number") {
        return true;
    }

    local dot = false;
    foreach (i, char in value) {
        if ((char >= '0' && char <= '9') || (i == 0 && char == '-')) {
            continue;
        }

        if (filter == "number" && char == '.' && !dot) {
            dot = true;
            continue;
        }

        return false;
    }

    return true;
}

function UiInput::change(value, position) {
    if (value == text) {
        caret = anchor = position;
        awake();
        repaint();
        return;
    }

    text = value;
    caret = anchor = position;
    awake();
    repaint();
    notify();
}

function UiInput::notify() {
    if (onChange != null) {
        local handler = onChange;
        handler(this, text);
    }
}

function UiInput::insert(what) {
    local start = uiMin(anchor, caret);
    local stop = uiMax(anchor, caret);
    local value = text.slice(0, start) + what + text.slice(stop);

    if (!accepts(value)) {
        return false;
    }

    change(value, start + what.len());
    return true;
}

function UiInput::setText(value) {
    if (value != text) {
        change(value, value.len());
    }
}

function UiInput::number(fallback = 0) {
    try {
        return filter == "int" ? text.tointeger() : text.tofloat();
    } catch (error) {
        return fallback;
    }
}

function UiInput::paste(value) {
    if (!isEnabled()) {
        return;
    }

    local clean = "";
    foreach (char in value) {
        local code = char & 0xFF;
        if (code >= 32) {
            clean += code.tochar();
        } else if (code == '\n' || code == '\t') {
            clean += " ";
        }
    }

    local free = maxLength - text.len() + selection().len();
    if (clean.len() > free) {
        clean = clean.slice(0, uiMax(0, free));
    }

    if (clean != "") {
        insert(clean);
    }
}
